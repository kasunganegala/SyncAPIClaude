namespace Cigas.AutoSync.Application.Services;

/// <summary>
/// Keeps dash.agent_status_current and dash.agent_daily_stats up to date in the same
/// transaction as the caller's own writes (SAD 6.8.6).
/// </summary>
public interface IAgentStatusTracker
{
    Task<AgentStatusCurrent> GetOrAddStatusAsync(string officeId, CancellationToken cancellationToken);

    Task<AgentDailyStat> GetOrAddDailyAsync(string officeId, DateOnly businessDate, CancellationToken cancellationToken);

    /// <summary>Applies a tally check result to the status row and the daily counters.</summary>
    void ApplyTally(AgentStatusCurrent status, AgentDailyStat daily, string tallyStatus, DateTime checkedAtUtc, bool isDayEnd,
        decimal? summaryBalance, decimal? imprestBalance, decimal? difference);

    /// <summary>Re-evaluates the last sync status after a change.</summary>
    void Refresh(AgentStatusCurrent status, DateTime nowUtc);
}

internal sealed class AgentStatusTracker(IStagingDbContext db) : IAgentStatusTracker
{
    public async Task<AgentStatusCurrent> GetOrAddStatusAsync(string officeId, CancellationToken cancellationToken)
    {
        AgentStatusCurrent? status = await db.AgentStatusCurrents.FirstOrDefaultAsync(s => s.OfficeId == officeId, cancellationToken);
        if (status is not null)
        {
            return status;
        }

        status = new AgentStatusCurrent { OfficeId = officeId, AgentStatus = AgentStatuses.Unknown };
        db.AgentStatusCurrents.Add(status);
        return status;
    }

    public async Task<AgentDailyStat> GetOrAddDailyAsync(string officeId, DateOnly businessDate, CancellationToken cancellationToken)
    {
        AgentDailyStat? daily = await db.AgentDailyStats
            .FirstOrDefaultAsync(d => d.OfficeId == officeId && d.BusinessDate == businessDate, cancellationToken);
        if (daily is not null)
        {
            return daily;
        }

        daily = new AgentDailyStat { OfficeId = officeId, BusinessDate = businessDate };
        db.AgentDailyStats.Add(daily);
        return daily;
    }

    public void ApplyTally(AgentStatusCurrent status, AgentDailyStat daily, string tallyStatus, DateTime checkedAtUtc, bool isDayEnd,
        decimal? summaryBalance, decimal? imprestBalance, decimal? difference)
    {
        if (status.LatestTallyCheckedAt is not null && status.LatestTallyCheckedAt >= checkedAtUtc)
        {
            return;
        }

        status.LatestTallyStatus = tallyStatus;
        status.LatestTallyCheckedAt = checkedAtUtc;
        status.LatestTallyIsDayEnd = isDayEnd;
        status.SummaryBalance = summaryBalance;
        status.ImprestBalance = imprestBalance;
        status.Difference = difference;

        switch (tallyStatus)
        {
            case TallyStatuses.Tallied:
                status.LastTalliedAt = checkedAtUtc;
                break;
            case TallyStatuses.NotTallied:
                daily.NotTalliedChecks++;
                daily.LastFailureAt = checkedAtUtc;
                break;
            case TallyStatuses.DayEndNotTallied or TallyStatuses.TallyError:
                daily.DayEndFailures++;
                daily.LastFailureAt = checkedAtUtc;
                break;
        }

        daily.UpdatedAt = checkedAtUtc;
    }

    public void Refresh(AgentStatusCurrent status, DateTime nowUtc)
    {
        status.LastSyncStatus = SyncStatusEvaluator.Evaluate(status);
        status.UpdatedAt = nowUtc;
    }
}
