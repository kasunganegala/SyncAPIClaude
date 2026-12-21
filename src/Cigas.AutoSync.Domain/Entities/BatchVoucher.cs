using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class BatchVoucher
{
    public string BatchId { get; set; } = null!;

    public string VovPiv { get; set; } = null!;

    public string Op { get; set; } = null!;

    public string? Hash { get; set; }

    public int LineCount { get; set; }

    public decimal Total { get; set; }

    public virtual Batch Batch { get; set; } = null!;

    public virtual ICollection<BatchRow> BatchRows { get; set; } = new List<BatchRow>();
}
