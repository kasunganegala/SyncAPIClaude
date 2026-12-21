namespace Cigas.AutoSync.Application.ReadModels;

/// <summary>
/// One office as shown on the dashboard: registry row plus its current status (SAD 6.8).
/// Built with EF Core (<see cref="AgentOverviewQueries.AgentOverviews"/>), not a database view.
/// Status fields are null when the office has no status row yet.
/// </summary>
public sealed class AgentOverview
{
    public string OfficeId { get; init; } = string.Empty;
    public string OfficeName { get; init; } = string.Empty;
    public string? HeadOfficeId { get; init; }
    public string OfficeType { get; init; } = string.Empty;
    public string? Location { get; init; }
    public string RegistryStatus { get; init; } = string.Empty;
    public string Transport { get; init; } = string.Empty;
    public string? AgentVersion { get; init; }
    public string? LastSyncStatus { get; init; }
    public DateTime? LastSyncAt { get; init; }
    public string? LastBatchId { get; init; }
    public string? LastBatchStatus { get; init; }
    public string? AgentStatus { get; init; }
    public DateTime? AgentStatusAt { get; init; }
    public DateTime? ConnectedSince { get; init; }
    public DateTime? LastHeartbeatAt { get; init; }
    public int? PendingCount { get; init; }
    public string? LastError { get; init; }
    public string? LatestTallyStatus { get; init; }
    public DateTime? LatestTallyCheckedAt { get; init; }
    public decimal? SummaryBalance { get; init; }
    public decimal? ImprestBalance { get; init; }
    public decimal? Difference { get; init; }
    public DateTime? LastTalliedAt { get; init; }
    public bool? FlagRejected { get; init; }
    public bool? FlagDelayed { get; init; }
    public bool? FlagNotClosed { get; init; }
    public bool? FlagMonthEndMissed { get; init; }
    public bool? FlagNotStarted { get; init; }
    public DateOnly? DayClosedDate { get; init; }
    public Guid? PendingCommandId { get; init; }
    public string? PendingCommandType { get; init; }
    public int? ConfigVersion { get; init; }
}

public static class AgentOverviewQueries
{
    /// <summary>
    /// Registry rows left-joined to their current status, as an EF Core query that stays composable
    /// (filters, sorting and paging are translated to SQL).
    /// </summary>
    public static IQueryable<AgentOverview> AgentOverviews(this IStagingDbContext db) =>
        from r in db.AgentRegistries.AsNoTracking()
        join s in db.AgentStatusCurrents.AsNoTracking() on r.OfficeId equals s.OfficeId into statuses
        from s in statuses.DefaultIfEmpty()
        select new AgentOverview
        {
            OfficeId = r.OfficeId,
            OfficeName = r.OfficeName,
            HeadOfficeId = r.HeadOfficeId,
            OfficeType = r.OfficeType,
            Location = r.Location,
            RegistryStatus = r.Status,
            Transport = r.Transport,
            AgentVersion = s.AgentVersion ?? r.AgentVersion,
            LastSyncStatus = s.LastSyncStatus,
            LastSyncAt = s.LastSyncAt,
            LastBatchId = s.LastBatchId,
            LastBatchStatus = s.LastBatchStatus,
            AgentStatus = s.AgentStatus,
            AgentStatusAt = s.AgentStatusAt,
            ConnectedSince = s.ConnectedSince,
            LastHeartbeatAt = s.LastHeartbeatAt,
            PendingCount = (int?)s.PendingCount,
            LastError = s.LastError,
            LatestTallyStatus = s.LatestTallyStatus,
            LatestTallyCheckedAt = s.LatestTallyCheckedAt,
            SummaryBalance = s.SummaryBalance,
            ImprestBalance = s.ImprestBalance,
            Difference = s.Difference,
            LastTalliedAt = s.LastTalliedAt,
            FlagRejected = (bool?)s.FlagRejected,
            FlagDelayed = (bool?)s.FlagDelayed,
            FlagNotClosed = (bool?)s.FlagNotClosed,
            FlagMonthEndMissed = (bool?)s.FlagMonthEndMissed,
            FlagNotStarted = (bool?)s.FlagNotStarted,
            DayClosedDate = s.DayClosedDate,
            PendingCommandId = s.PendingCommandId,
            PendingCommandType = s.PendingCommandType,
            ConfigVersion = s.ConfigVersion
        };
}
