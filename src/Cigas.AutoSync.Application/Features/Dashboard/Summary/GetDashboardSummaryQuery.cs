using Cigas.AutoSync.Application.Features.Dashboard.Statistics;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Dashboard.Summary;

/// <summary>GET /api/v1/dashboard/summary: the landing page (SAD 6.8.3, wireframe W1).</summary>
public sealed record GetDashboardSummaryQuery(DashboardFilter Filter) : IQuery<DashboardSummaryResponse>;

public sealed record DashboardSummaryResponse(
    DateTimeOffset AsOf,
    DateOnly BusinessDate,
    SummaryKpis Kpis,
    IReadOnlyList<StatusCount> SyncStatuses,
    IReadOnlyList<StatusCount> AgentStatuses,
    IReadOnlyList<StatusCount> AlertFlags,
    IReadOnlyList<SlotProgress> Slots,
    IReadOnlyList<OfficeRows> TopByRows,
    IReadOnlyList<OfficeFailures> TopByFailures);

/// <param name="SyncSuccessPercent">Share of active agents whose last sync status is Synced or No new data.</param>
public sealed record SummaryKpis(
    int ActiveAgents,
    decimal SyncSuccessPercent,
    int AgentsOnline,
    int DayClosedYesterday,
    long TotalRowsSyncedToday);

public sealed record StatusCount(string Status, int Count);

/// <param name="State">PASSED, CURRENT or UPCOMING.</param>
public sealed record SlotProgress(string Time, string State, int OfficesSynced, int ActiveAgents);

public static class SlotStates
{
    public const string Passed = "PASSED";
    public const string Current = "CURRENT";
    public const string Upcoming = "UPCOMING";
    public const string NeverSynced = "NONE";
}

internal sealed class GetDashboardSummaryQueryHandler(
    IStagingDbContext db,
    IOfficeScope scope,
    IUserContext user,
    IAgentConfigurationService configurationService,
    ISyncScheduleCalculator schedule,
    IStatisticsReader statistics,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options)
    : IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryResponse>
{
    public async Task<Result<DashboardSummaryResponse>> Handle(GetDashboardSummaryQuery query, CancellationToken cancellationToken)
    {
        DashboardSettings settings = options.Value.Dashboard;
        DateOnly date = query.Filter.Date ?? clock.Today;
        DateOnly yesterday = date.AddDays(-1);
        string? scopeId = user.Role == DashboardRoles.HeadOfficeUser ? user.HeadOfficeId : null;

        // Inactive offices are not counted (SAD 6.8.1).
        var agents = await scope.Apply(db.VAgentOverviews.AsNoTracking())
            .Where(a => a.RegistryStatus == AgentRegistryStatuses.Active)
            .ApplyFilter(query.Filter)
            .Select(a => new
            {
                a.LastSyncStatus, a.LastSyncAt, a.AgentStatus, a.FlagRejected, a.FlagDelayed,
                a.FlagNotClosed, a.FlagNotStarted, a.DayClosedDate
            })
            .ToListAsync(cancellationToken);

        int active = agents.Count;
        int success = agents.Count(a => a.LastSyncStatus is not null && SyncStatuses.Success.Contains(a.LastSyncStatus));

        var syncStatuses = SyncStatuses.PiePriority
            .Select(s => new StatusCount(s, agents.Count(a => a.LastSyncStatus == s)))
            .Append(new StatusCount(SlotStates.NeverSynced, agents.Count(a => a.LastSyncStatus is null)))
            .ToList();

        var agentStatuses = new[] { AgentStatuses.Online, AgentStatuses.Offline, AgentStatuses.NetworkError, AgentStatuses.Unknown }
            .Select(s => new StatusCount(s, agents.Count(a => (a.AgentStatus ?? AgentStatuses.Unknown) == s)))
            .ToList();

        var alertFlags = new List<StatusCount>
        {
            new(AlertFlags.Rejected, agents.Count(a => a.FlagRejected == true)),
            new(AlertFlags.Delayed, agents.Count(a => a.FlagDelayed == true)),
            new(AlertFlags.NotClosed, agents.Count(a => a.FlagNotClosed == true)),
            new(AlertFlags.NotStarted, agents.Count(a => a.FlagNotStarted == true))
        };

        long rowsToday = (await statistics.RowsAppliedPerDayAsync(date, date, scopeId, cancellationToken)).Sum(r => r.Rows);

        var kpis = new SummaryKpis(
            active,
            active == 0 ? 0 : Math.Round(success * 100m / active, 1),
            agents.Count(a => a.AgentStatus == AgentStatuses.Online),
            agents.Count(a => a.DayClosedDate >= yesterday),
            rowsToday);

        // Today's sync slots and how many offices synced since each slot started.
        var slots = new List<SlotProgress>();
        AgentConfig? global = await configurationService.GetCurrentGlobalAsync(cancellationToken);
        if (global is not null)
        {
            IReadOnlyList<TimeOnly> times = schedule.ParseSlots(global.SyncTimes);
            DateTime nowUtc = clock.UtcNow;
            for (int i = 0; i < times.Count; i++)
            {
                DateTime startUtc = clock.ToUtc(date, times[i]);
                DateTime endUtc = startUtc.AddSeconds(global.SlotWindowSeconds);
                string state = nowUtc >= endUtc ? SlotStates.Passed : nowUtc >= startUtc ? SlotStates.Current : SlotStates.Upcoming;
                int synced = agents.Count(a => a.LastSyncAt >= startUtc);
                slots.Add(new SlotProgress(times[i].ToString(TimeFormats.HourMinute, System.Globalization.CultureInfo.InvariantCulture), state, synced, active));
            }
        }

        int top = settings.DefaultTopCount;
        IReadOnlyList<OfficeRows> topRows = await statistics.TopByRowsAsync(date, date, top, scopeId, cancellationToken);
        IReadOnlyList<OfficeFailures> topFailures = await statistics.TopByFailuresAsync(date, date, top, scopeId, cancellationToken);

        return new DashboardSummaryResponse(clock.Now, date, kpis, syncStatuses, agentStatuses, alertFlags, slots, topRows, topFailures);
    }
}
