using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class AgentConfigOverride
{
    public string OfficeId { get; set; } = null!;

    public int Version { get; set; }

    public string SettingsJson { get; set; } = null!;

    public string? ChangeReason { get; set; }

    public string ChangedBy { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public virtual AgentRegistry Office { get; set; } = null!;
}
