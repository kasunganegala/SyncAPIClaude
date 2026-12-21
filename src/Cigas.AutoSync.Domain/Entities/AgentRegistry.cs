using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class AgentRegistry
{
    public string OfficeId { get; set; } = null!;

    public string OfficeName { get; set; } = null!;

    public string? HeadOfficeId { get; set; }

    public string OfficeType { get; set; } = null!;

    public string? Location { get; set; }

    public string? CertThumbprint { get; set; }

    public string? CertSerialNumber { get; set; }

    public DateTime? CertExpiresAt { get; set; }

    public string Status { get; set; } = null!;

    public string Transport { get; set; } = null!;

    public string? AgentVersion { get; set; }

    public DateTime? LastSeenAt { get; set; }

    public string? LastRemoteIp { get; set; }

    public DateTime? LastConnectedAt { get; set; }

    public string? LastDisconnectReason { get; set; }

    public DateTime? EnrolledAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? RevokedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual AgentConfigOverride? AgentConfigOverride { get; set; }

    public virtual AgentConnection? AgentConnection { get; set; }

    public virtual ICollection<AgentDailyStat> AgentDailyStats { get; set; } = new List<AgentDailyStat>();

    public virtual AgentStatusCurrent? AgentStatusCurrent { get; set; }

    public virtual ICollection<Batch> Batches { get; set; } = new List<Batch>();

    public virtual ICollection<Command> Commands { get; set; } = new List<Command>();

    public virtual ICollection<EnrolmentCode> EnrolmentCodes { get; set; } = new List<EnrolmentCode>();

    public virtual ICollection<Heartbeat> Heartbeats { get; set; } = new List<Heartbeat>();

    public virtual ICollection<TallyCheck> TallyChecks { get; set; } = new List<TallyCheck>();
}
