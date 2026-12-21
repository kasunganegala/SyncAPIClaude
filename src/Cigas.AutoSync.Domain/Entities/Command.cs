using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class Command
{
    public Guid CommandId { get; set; }

    public string OfficeId { get; set; } = null!;

    public string Type { get; set; } = null!;

    public string? PayloadJson { get; set; }

    public string Status { get; set; } = null!;

    public int Attempts { get; set; }

    public Guid? BroadcastId { get; set; }

    public string? Reason { get; set; }

    public string RequestedBy { get; set; } = null!;

    public DateTime RequestedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? SentAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? Result { get; set; }

    public virtual AgentRegistry Office { get; set; } = null!;
}
