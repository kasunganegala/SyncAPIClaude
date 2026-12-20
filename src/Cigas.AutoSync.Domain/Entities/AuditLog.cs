using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class AuditLog
{
    public long AuditLogId { get; set; }

    public DateTime At { get; set; }

    public string UserName { get; set; } = null!;

    public string Action { get; set; } = null!;

    public string TargetType { get; set; } = null!;

    public string? TargetId { get; set; }

    public string? OfficeId { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public string? Reason { get; set; }

    public string? Result { get; set; }

    public string? RequestId { get; set; }

    public string? SourceIp { get; set; }
}
