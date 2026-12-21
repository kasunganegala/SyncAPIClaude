using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class AgentConnection
{
    public string OfficeId { get; set; } = null!;

    public string GatewayNode { get; set; } = null!;

    public string? RemoteIp { get; set; }

    public string? AgentVersion { get; set; }

    public int? ConfigVersion { get; set; }

    public DateTime ConnectedAt { get; set; }

    public DateTime LastSeenAt { get; set; }

    public virtual AgentRegistry Office { get; set; } = null!;
}
