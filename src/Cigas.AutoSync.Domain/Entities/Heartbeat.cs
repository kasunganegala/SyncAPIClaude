using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class Heartbeat
{
    public long HeartbeatId { get; set; }

    public string OfficeId { get; set; } = null!;

    public DateTime ReceivedAt { get; set; }

    public string? AgentVersion { get; set; }

    public int? ConfigVersion { get; set; }

    public long? LastConfirmedSequence { get; set; }

    public int PendingCount { get; set; }

    public int FailedAttempts { get; set; }

    public string? LastError { get; set; }

    public bool Stopping { get; set; }

    public string? TallyStatus { get; set; }

    public bool? TallyIsFinal { get; set; }

    public decimal? SummaryBalance { get; set; }

    public decimal? ImprestBalance { get; set; }

    public decimal? Difference { get; set; }

    public DateTime? TallyCheckedAt { get; set; }

    public string? RequestId { get; set; }

    public virtual AgentRegistry Office { get; set; } = null!;
}
