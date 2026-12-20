using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class AgentConfig
{
    public int Version { get; set; }

    public List<string> SyncTimes { get; set; } = null!;

    public int SlotWindowSeconds { get; set; }

    public TimeOnly CutOffTime { get; set; }

    public TimeOnly MonthEndCutOffTime { get; set; }

    public int JitterSeconds { get; set; }

    public int KeepaliveSeconds { get; set; }

    public int HeartbeatMinutes { get; set; }

    public string SyncApiUrl { get; set; } = null!;

    public string MinAgentVersion { get; set; } = null!;

    public string? ChangeReason { get; set; }

    public string ChangedBy { get; set; } = null!;

    public DateTime ChangedAt { get; set; }
}
