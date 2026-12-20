namespace Cigas.AutoSync.Application.Services;

/// <summary>
/// Works out the last sync status shown on the dashboard (SAD 6.8.1). When several rules
/// match, the first in this order wins: Month-end missed, Day-end not tallied, Retrying,
/// Not tallied, Received, No new data, Synced.
/// </summary>
public static class SyncStatusEvaluator
{
    public static string? Evaluate(AgentStatusCurrent status)
    {
        if (status.FlagMonthEndMissed)
        {
            return SyncStatuses.MonthEndMissed;
        }

        if (status.LatestTallyStatus is TallyStatuses.DayEndNotTallied or TallyStatuses.TallyError)
        {
            return SyncStatuses.DayEndNotTallied;
        }

        if (status.PendingCount > 0 && status.FailedAttempts > 0)
        {
            return SyncStatuses.Retrying;
        }

        if (status.LatestTallyStatus == TallyStatuses.NotTallied)
        {
            return SyncStatuses.NotTallied;
        }

        if (status.LastBatchStatus is BatchStatuses.Accepted or BatchStatuses.Processing)
        {
            return SyncStatuses.Received;
        }

        bool heartbeatAfterLastBatch = status.LastHeartbeatAt is not null
            && (status.LastBatchReceivedAt is null || status.LastHeartbeatAt > status.LastBatchReceivedAt);

        if (heartbeatAfterLastBatch && status.PendingCount == 0
            && status.LastBatchStatus is null or BatchStatuses.Applied)
        {
            return SyncStatuses.NoNewData;
        }

        return status.LastBatchStatus == BatchStatuses.Applied ? SyncStatuses.Synced : status.LastSyncStatus;
    }
}
