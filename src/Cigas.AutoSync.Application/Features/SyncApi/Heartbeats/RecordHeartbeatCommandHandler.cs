using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Cigas.AutoSync.Application.Features.Gateway.Replies;
using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.SyncApi.Heartbeats;

/// <summary>
/// Records a heartbeat and its tally result, updates the dashboard summary tables and returns
/// batch statuses, the next sync time and any undelivered commands (pull fallback, SAD 6.9.4).
/// </summary>
internal sealed class RecordHeartbeatCommandHandler(
    IStagingDbContext db,
    IAgentStatusTracker statusTracker,
    IAgentConfigurationService configurationService,
    ISyncScheduleCalculator schedule,
    ICommandQueue commandQueue,
    IAgentReplyRecorder replyRecorder,
    IDashboardNotifier notifier,
    ISriLankaClock clock,
    IRequestContext request,
    IOptions<SyncApiConfigurations> options,
    ILogger<RecordHeartbeatCommandHandler> logger)
    : ICommandHandler<RecordHeartbeatCommand, HeartbeatResponse>
{
    private readonly SyncApiSettings _settings = options.Value.SyncApi;

    public async Task<Result<HeartbeatResponse>> Handle(RecordHeartbeatCommand command, CancellationToken cancellationToken)
    {
        HeartbeatRequest hb = command.Request;
        DateTime now = clock.UtcNow;

        AgentRegistry? agent = await db.AgentRegistries.FirstOrDefaultAsync(a => a.OfficeId == command.OfficeId, cancellationToken);
        if (agent is null)
        {
            return AgentErrors.NotFound(command.OfficeId);
        }

        Result<EffectiveConfiguration> configuration = await configurationService.GetEffectiveAsync(command.OfficeId, cancellationToken);
        if (configuration.IsFailure)
        {
            return configuration.Error;
        }

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.Heartbeats.Add(new Heartbeat
            {
                OfficeId = command.OfficeId,
                ReceivedAt = now,
                AgentVersion = hb.AgentVersion,
                ConfigVersion = hb.ConfigVersion,
                LastConfirmedSequence = hb.LastConfirmedSequence,
                PendingCount = hb.PendingCount,
                FailedAttempts = hb.FailedAttempts,
                LastError = hb.LastError,
                Stopping = hb.Stopping,
                TallyStatus = hb.Tally?.Status,
                TallyIsFinal = hb.Tally?.IsFinal,
                SummaryBalance = hb.Tally?.SummaryBalance,
                ImprestBalance = hb.Tally?.ImprestBalance,
                Difference = hb.Tally?.Difference,
                TallyCheckedAt = hb.Tally?.CheckedAt.UtcDateTime,
                RequestId = request.RequestId
            });

            AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(command.OfficeId, cancellationToken);
            AgentDailyStat daily = await statusTracker.GetOrAddDailyAsync(command.OfficeId, clock.ToBusinessDate(now), cancellationToken);

            if (hb.Tally is not null)
            {
                await RecordTallyAsync(command.OfficeId, hb.Tally, now, cancellationToken);
                statusTracker.ApplyTally(status, daily, hb.Tally.Status, hb.Tally.CheckedAt.UtcDateTime, hb.Tally.IsFinal,
                    hb.Tally.SummaryBalance, hb.Tally.ImprestBalance, hb.Tally.Difference);
            }

            // Count a failed send once per slot: only when failures start (backoff retries do not inflate it).
            if (hb.FailedAttempts > 0 && status.FailedAttempts == 0)
            {
                daily.FailedSendSlots++;
                daily.LastFailureAt = now;
            }

            status.LastHeartbeatAt = now;
            status.LastContactAt = now;
            status.PendingCount = hb.PendingCount;
            status.FailedAttempts = hb.FailedAttempts;
            status.LastError = hb.LastError;
            status.AgentVersion = hb.AgentVersion ?? status.AgentVersion;
            status.ConfigVersion = hb.ConfigVersion ?? status.ConfigVersion;
            if (hb.PendingCount == 0 && hb.Tally?.Status != TallyStatuses.NotTallied)
            {
                status.LastSyncAt = now;
            }

            if (hb.Stopping && agent.Transport == AgentTransports.PullOnly)
            {
                status.AgentStatus = AgentStatuses.Offline;
                status.AgentStatusAt = now;
            }

            statusTracker.Refresh(status, now);

            agent.LastSeenAt = now;
            agent.LastRemoteIp = request.RemoteIp;
            agent.AgentVersion = hb.AgentVersion ?? agent.AgentVersion;
            agent.UpdatedAt = now;
            daily.UpdatedAt = now;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        foreach (AgentReply reply in hb.CommandResults)
        {
            await replyRecorder.RecordAsync(command.OfficeId, reply, cancellationToken);
        }

        ApplicationLog.HeartbeatRecorded(logger, command.OfficeId, hb.PendingCount, hb.Tally?.Status);

        List<BatchStatusItem> batchStatuses = await db.Batches.AsNoTracking()
            .Where(b => b.OfficeId == command.OfficeId)
            .OrderByDescending(b => b.Sequence)
            .Take(_settings.HeartbeatBatchStatusCount)
            .Select(b => new BatchStatusItem(b.BatchId, b.Sequence, b.Status, b.RejectReason))
            .ToListAsync(cancellationToken);

        IReadOnlyList<CommandMessage> pending = await commandQueue.TakeOutstandingAsync(
            command.OfficeId, _settings.PendingCommandsInResponse, cancellationToken);

        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.HeartbeatReceived, command.OfficeId, agent.HeadOfficeId,
                new { hb.PendingCount, tally = hb.Tally?.Status }, clock.Now),
            cancellationToken);

        return new HeartbeatResponse(
            batchStatuses.Select(b => b with { Status = BatchStatusNames.FromStatus(b.Status) }).ToList(),
            schedule.NextSyncAt(command.OfficeId, configuration.Value, clock.Now),
            configuration.Value.ConfigVersion,
            pending);
    }

    private async Task RecordTallyAsync(string officeId, HeartbeatTally tally, DateTime now, CancellationToken cancellationToken)
    {
        DateTime checkedAt = tally.CheckedAt.UtcDateTime;
        bool known = await db.TallyChecks.AnyAsync(t => t.OfficeId == officeId && t.CheckedAt == checkedAt, cancellationToken);
        if (known)
        {
            return;
        }

        db.TallyChecks.Add(new TallyCheck
        {
            OfficeId = officeId,
            CheckedAt = checkedAt,
            Status = tally.Status,
            SummaryBalance = tally.SummaryBalance,
            ImprestBalance = tally.ImprestBalance,
            Difference = tally.Difference ?? (tally.SummaryBalance - tally.ImprestBalance),
            IsDayEnd = tally.IsFinal,
            Source = TallyCheckSources.Heartbeat,
            ReceivedAt = now
        });
    }
}
