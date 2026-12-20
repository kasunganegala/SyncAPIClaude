using System;
using System.Collections.Generic;

namespace Cigas.AutoSync.Domain.Entities;

public partial class BatchRow
{
    public string BatchId { get; set; } = null!;

    public string VovPiv { get; set; } = null!;

    public int LineNo { get; set; }

    public DateOnly Date { get; set; }

    public string? Type { get; set; }

    public string? ImpNo { get; set; }

    public string? BankCode { get; set; }

    public string? Receipt { get; set; }

    public string? Whom { get; set; }

    public string? AccCode { get; set; }

    public string? Rp { get; set; }

    public decimal Cash { get; set; }

    public string? ChequeNo { get; set; }

    public string? Realaized { get; set; }

    public DateOnly? RelDate { get; set; }

    public string? Slips { get; set; }

    public decimal Total { get; set; }

    public int Month { get; set; }

    public string? Description { get; set; }

    public string? ImpType { get; set; }

    public virtual BatchVoucher BatchVoucher { get; set; } = null!;
}
