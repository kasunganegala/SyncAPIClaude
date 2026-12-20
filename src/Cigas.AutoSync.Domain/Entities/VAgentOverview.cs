using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class VAgentOverview
{
    public string? OfficeId { get; set; }

    public string? OfficeName { get; set; }

    public string? HeadOfficeId { get; set; }

    public string? OfficeType { get; set; }

    public string? Location { get; set; }

    public string? RegistryStatus { get; set; }

    public string? Transport { get; set; }

    public string? AgentVersion { get; set; }

    public string? LastSyncStatus { get; set; }

    public DateTime? LastSyncAt { get; set; }

    public string? LastBatchId { get; set; }

    public string? LastBatchStatus { get; set; }

    public string? AgentStatus { get; set; }

    public DateTime? AgentStatusAt { get; set; }

    public DateTime? ConnectedSince { get; set; }

    public DateTime? LastHeartbeatAt { get; set; }

    public int? PendingCount { get; set; }

    public string? LastError { get; set; }

    public string? LatestTallyStatus { get; set; }

    public DateTime? LatestTallyCheckedAt { get; set; }

    public decimal? SummaryBalance { get; set; }

    public decimal? ImprestBalance { get; set; }

    public decimal? Difference { get; set; }

    public DateTime? LastTalliedAt { get; set; }

    public bool? FlagRejected { get; set; }

    public bool? FlagDelayed { get; set; }

    public bool? FlagNotClosed { get; set; }

    public bool? FlagMonthEndMissed { get; set; }

    public bool? FlagNotStarted { get; set; }

    public DateOnly? DayClosedDate { get; set; }

    public Guid? PendingCommandId { get; set; }

    public string? PendingCommandType { get; set; }

    public int? ConfigVersion { get; set; }
}
