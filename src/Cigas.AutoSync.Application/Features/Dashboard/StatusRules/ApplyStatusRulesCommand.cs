using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Dashboard.StatusRules;

/// <summary>
/// The one-minute job that applies the time-based rules to dash.agent_status_current (SAD 6.8.6):
/// agent status (Online, Offline, Network error, Unknown), Delayed, Day closed, Not closed,
/// Month-end missed and Not started, then re-evaluates the last sync status.
/// </summary>
public sealed record ApplyStatusRulesCommand : ICommand<int>;

internal sealed class ApplyStatusRulesCommandHandler(
    IStagingDbContext db,
    IAgentConfigurationService configurationService,
    ISyncScheduleCalculator schedule,
    IAgentStatusTracker statusTracker,
    IWorkingHours workingHours,
    IDashboardNotifier notifier,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options,
    ILogger<ApplyStatusRulesCommandHandler> logger)
    : ICommandHandler<ApplyStatusRulesCommand, int>
{
    private static readonly IReadOnlySet<string> CleanStopReasons = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        DisconnectReasons.SignOut, DisconnectReasons.Shutdown, DisconnectReasons.Sleep, DisconnectReasons.Exit
    };

    public async Task<Result<int>> Handle(ApplyStatusRulesCommand command, CancellationToken cancellationToken)
    {
        DashboardSettings settings = options.Value.Dashboard;
        DateTimeOffset nowLocal = clock.Now;
        DateTime nowUtc = clock.UtcNow;
        DateOnly today = clock.Today;
        DateOnly yesterday = today.AddDays(-1);
        DateTime todayStartUtc = clock.ToUtc(today, TimeOnly.MinValue);
        DateTime yesterdayStartUtc = clock.ToUtc(yesterday, TimeOnly.MinValue);
        bool workingTime = workingHours.IsWorkingTime(nowLocal);
        bool workingDay = workingHours.IsWorkingDay(today);

        // Start of the latest slot that passed more than the Delayed threshold ago.
        DateTime? delayedSlotUtc = null;
        AgentConfig? global = await configurationService.GetCurrentGlobalAsync(cancellationToken);
        if (global is not null && workingDay)
        {
            delayedSlotUtc = schedule.ParseSlots(global.SyncTimes)
                .Select(t => clock.ToUtc(today, t))
                .Where(start => start.AddMinutes(settings.DelayedAfterMinutes) <= nowUtc)
                .Select(start => (DateTime?)start)
                .LastOrDefault();
        }

        var agents = await db.AgentRegistries.AsNoTracking()
            .Where(a => a.Status == AgentRegistryStatuses.Active)
            .Select(a => new { a.OfficeId, a.HeadOfficeId, a.Transport, a.LastDisconnectReason, a.LastConnectedAt })
            .ToListAsync(cancellationToken);

        HashSet<string> connected = (await db.AgentConnections.AsNoTracking()
            .Where(c => c.LastSeenAt >= nowUtc.AddSeconds(-(settings.OnlineKeepaliveSeconds + options.Value.AgentGateway.LastSeenFlushSeconds)))
            .Select(c => c.OfficeId)
            .ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);

        // Final tallied check of a day closes the day (received before 00:00 of the next day).
        var dayEndTallied = await db.TallyChecks.AsNoTracking()
            .Where(t => t.IsDayEnd && t.Status == TallyStatuses.Tallied && t.CheckedAt >= yesterdayStartUtc)
            .Select(t => new { t.OfficeId, t.CheckedAt })
            .ToListAsync(cancellationToken);
        Dictionary<string, DateOnly> closedDay = dayEndTallied
            .GroupBy(t => t.OfficeId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Max(t => clock.ToBusinessDate(t.CheckedAt)), StringComparer.Ordinal);

        Dictionary<string, AgentStatusCurrent> statuses = await db.AgentStatusCurrents
            .ToDictionaryAsync(s => s.OfficeId, StringComparer.Ordinal, cancellationToken);

        bool yesterdayWasMonthEnd = yesterday.Month != today.Month;
        int changed = 0;

        foreach (var agent in agents)
        {
            if (!statuses.TryGetValue(agent.OfficeId, out AgentStatusCurrent? s))
            {
                s = await statusTracker.GetOrAddStatusAsync(agent.OfficeId, cancellationToken);
            }

            string before = Snapshot(s);

            string agentStatus = AgentStatusFor(agent.Transport, agent.LastDisconnectReason, connected.Contains(agent.OfficeId), s, nowUtc, workingTime, settings);
            if (agentStatus != s.AgentStatus)
            {
                s.AgentStatus = agentStatus;
                s.AgentStatusAt = nowUtc;
            }

            // Day closed / Not closed / Month-end missed.
            if (closedDay.TryGetValue(agent.OfficeId, out DateOnly closed) && (s.DayClosedDate is null || closed > s.DayClosedDate))
            {
                s.DayClosedDate = closed;
                AgentDailyStat daily = await statusTracker.GetOrAddDailyAsync(agent.OfficeId, closed, cancellationToken);
                daily.DayClosed = true;
                daily.UpdatedAt = nowUtc;
            }

            bool yesterdayClosed = s.DayClosedDate >= yesterday;
            s.FlagNotClosed = workingHours.IsWorkingDay(yesterday) && !yesterdayClosed;

            if (yesterdayWasMonthEnd && !yesterdayClosed && !s.FlagMonthEndMissed)
            {
                s.FlagMonthEndMissed = true;
                AgentDailyStat daily = await statusTracker.GetOrAddDailyAsync(agent.OfficeId, yesterday, cancellationToken);
                daily.MonthEndFailures++;
                daily.LastFailureAt = nowUtc;
                daily.UpdatedAt = nowUtc;
            }
            else if (s.FlagMonthEndMissed && s.DayClosedDate >= today)
            {
                s.FlagMonthEndMissed = false;
            }

            // Delayed: a sync slot passed more than an hour ago without a successful sync.
            s.FlagDelayed = delayedSlotUtc is not null && (s.LastSyncAt is null || s.LastSyncAt < delayedSlotUtc);

            // Not started: on a working day, not connected by 10:00.
            s.FlagNotStarted = workingDay
                && TimeOnly.FromDateTime(nowLocal.DateTime) >= workingHours.NotStartedFlagTime
                && agent.Transport == AgentTransports.Socket
                && !connected.Contains(agent.OfficeId)
                && (agent.LastConnectedAt is null || agent.LastConnectedAt < todayStartUtc);

            s.LastSyncStatus = SyncStatusEvaluator.Evaluate(s);

            if (!string.Equals(before, Snapshot(s), StringComparison.Ordinal))
            {
                s.UpdatedAt = nowUtc;
                changed++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        ApplicationLog.StatusRulesApplied(logger, changed);

        // Dashboard pages refresh from the summary tables every minute (SAD 6.8.3).
        await notifier.PublishAsync(new DashboardEvent(DashboardEventTypes.SummaryChanged, null, null, new { changed }, clock.Now), cancellationToken);
        return changed;
    }

    private static string AgentStatusFor(
        string transport,
        string? lastDisconnectReason,
        bool isConnected,
        AgentStatusCurrent s,
        DateTime nowUtc,
        bool workingTime,
        DashboardSettings settings)
    {
        if (s.LastContactAt is null || s.LastContactAt < nowUtc.AddDays(-settings.UnknownAfterDays))
        {
            return AgentStatuses.Unknown;
        }

        if (transport != AgentTransports.Socket)
        {
            // PullOnly / LongPoll: last heartbeat or sync request within 70 minutes.
            return s.LastContactAt >= nowUtc.AddMinutes(-settings.PullOnlyOnlineMinutes) ? AgentStatuses.Online : AgentStatuses.Offline;
        }

        if (isConnected)
        {
            return AgentStatuses.Online;
        }

        bool cleanStop = lastDisconnectReason is not null && CleanStopReasons.Contains(lastDisconnectReason);
        if (cleanStop)
        {
            return AgentStatuses.Offline;
        }

        // Lost without BYE: Network error in working hours once the grace period passes; Offline after the cut-off.
        DateTime lostAt = s.AgentStatusAt ?? s.LastContactAt.Value;
        if (s.AgentStatus == AgentStatuses.Online && lostAt > nowUtc.AddMinutes(-settings.NetworkErrorGraceMinutes))
        {
            return AgentStatuses.Online;
        }

        return workingTime ? AgentStatuses.NetworkError : AgentStatuses.Offline;
    }

    private static string Snapshot(AgentStatusCurrent s) =>
        string.Join('|', s.AgentStatus, s.LastSyncStatus, s.FlagDelayed, s.FlagNotClosed, s.FlagMonthEndMissed, s.FlagNotStarted, s.DayClosedDate);
}
