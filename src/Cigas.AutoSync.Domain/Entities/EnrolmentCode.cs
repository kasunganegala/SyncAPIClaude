using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class EnrolmentCode
{
    public long EnrolmentCodeId { get; set; }

    public string OfficeId { get; set; } = null!;

    public string CodeHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public string? UsedFromIp { get; set; }

    public string CreatedBy { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual AgentRegistry Office { get; set; } = null!;
}
