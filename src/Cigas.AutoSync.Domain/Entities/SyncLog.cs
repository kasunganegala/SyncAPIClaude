using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class SyncLog
{
    public long SyncLogId { get; set; }

    public DateTime At { get; set; }

    public string? OfficeId { get; set; }

    public string? BatchId { get; set; }

    public Guid? CommandId { get; set; }

    public string? RequestId { get; set; }

    public string Level { get; set; } = null!;

    public string Event { get; set; } = null!;

    public string? Detail { get; set; }
}
