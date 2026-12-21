using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class AgentStatusCurrent
{
    public string OfficeId { get; set; } = null!;

    public string? LastSyncStatus { get; set; }

    public DateTime? LastSyncAt { get; set; }

    public string? LastBatchId { get; set; }

    public string? LastBatchStatus { get; set; }

    public DateTime? LastBatchReceivedAt { get; set; }

    public DateTime? LastBatchAppliedAt { get; set; }

    public string AgentStatus { get; set; } = null!;

    public DateTime? AgentStatusAt { get; set; }

    public DateTime? ConnectedSince { get; set; }

    public DateTime? LastHeartbeatAt { get; set; }

    public DateTime? LastContactAt { get; set; }

    public int PendingCount { get; set; }

    public int FailedAttempts { get; set; }

    public string? LastError { get; set; }

    public string? LatestTallyStatus { get; set; }

    public DateTime? LatestTallyCheckedAt { get; set; }

    public bool LatestTallyIsDayEnd { get; set; }

    public decimal? SummaryBalance { get; set; }

    public decimal? ImprestBalance { get; set; }

    public decimal? Difference { get; set; }

    public DateTime? LastTalliedAt { get; set; }

    public bool FlagRejected { get; set; }

    public bool FlagDelayed { get; set; }

    public bool FlagNotClosed { get; set; }

    public bool FlagMonthEndMissed { get; set; }

    public bool FlagNotStarted { get; set; }

    public DateOnly? DayClosedDate { get; set; }

    public Guid? PendingCommandId { get; set; }

    public string? PendingCommandType { get; set; }

    public string? AgentVersion { get; set; }

    public int? ConfigVersion { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual AgentRegistry Office { get; set; } = null!;
}
