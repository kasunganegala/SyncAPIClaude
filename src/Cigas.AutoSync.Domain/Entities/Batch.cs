using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class Batch
{
    public string BatchId { get; set; } = null!;

    public string OfficeId { get; set; } = null!;

    public int FinYear { get; set; }

    public long Sequence { get; set; }

    public string SchemaVersion { get; set; } = null!;

    public string? AgentVersion { get; set; }

    public int VoucherCount { get; set; }

    public int RowCount { get; set; }

    public decimal SumCash { get; set; }

    public decimal SumTotal { get; set; }

    public string ContentHash { get; set; } = null!;

    public string TallyStatus { get; set; } = null!;

    public DateTime ExtractedAt { get; set; }

    public string Status { get; set; } = null!;

    public string? RejectReason { get; set; }

    public int ChangedCount { get; set; }

    public DateTime ReceivedAt { get; set; }

    public DateTime? AppliedAt { get; set; }

    public string? RequestId { get; set; }

    public byte[] PayloadGz { get; set; } = null!;

    public virtual ICollection<BatchVoucher> BatchVouchers { get; set; } = new List<BatchVoucher>();

    public virtual AgentRegistry Office { get; set; } = null!;
}
