namespace Cigas.AutoSync.Application.Features.SyncApi.Batches;

/// <summary>Batch payload sent by the agent (SAD Appendix B.1).</summary>
public sealed record BatchPayload
{
    public string SchemaVersion { get; init; } = string.Empty;

    public string BatchId { get; init; } = string.Empty;

    public string OfficeId { get; init; } = string.Empty;

    public string? HeadOfficeId { get; init; }

    public string? OfficeType { get; init; }

    public long Sequence { get; init; }

    public int FinYear { get; init; }

    public string? AgentVersion { get; init; }

    public DateTimeOffset ExtractedAt { get; init; }

    public BatchControl Control { get; init; } = new();

    public BatchTally Tally { get; init; } = new();

    public string ContentHash { get; init; } = string.Empty;

    public IReadOnlyList<BatchVoucherPayload> Vouchers { get; init; } = [];
}

public sealed record BatchControl
{
    public int VoucherCount { get; init; }

    public int RowCount { get; init; }

    public decimal SumCash { get; init; }

    public decimal SumTotal { get; init; }
}

public sealed record BatchTally
{
    public string Status { get; init; } = string.Empty;

    public DateTimeOffset CheckedAt { get; init; }

    public decimal? SummaryBalance { get; init; }

    public decimal? ImprestBalance { get; init; }

    public bool IsFinal { get; init; }
}

public sealed record BatchVoucherPayload
{
    public string VovPIV { get; init; } = string.Empty;

    public string Op { get; init; } = string.Empty;

    public string? Hash { get; init; }

    public IReadOnlyList<BatchRowPayload>? Rows { get; init; }
}

/// <summary>One [dbo].[Cash] row. Property names follow the NEWCIGAS columns.</summary>
public sealed record BatchRowPayload
{
    public int Line { get; init; }

    public DateOnly Date { get; init; }

    public string? Type { get; init; }

    public string? ImpNo { get; init; }

    public string? BankCode { get; init; }

    public string? Receipt { get; init; }

    public string? Whom { get; init; }

    public string? AccCode { get; init; }

    public string? Rp { get; init; }

    public decimal Cash { get; init; }

    public string? ChequeNo { get; init; }

    public string? Realaized { get; init; }

    public DateOnly? RelDate { get; init; }

    public string? Slips { get; init; }

    public decimal Total { get; init; }

    public int Month { get; init; }

    public string? Description { get; init; }

    public string? ImpType { get; init; }
}
