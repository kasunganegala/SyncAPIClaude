namespace Cigas.AutoSync.Application.Features.SyncApi.Batches;

/// <summary>Receipt returned after the batch is committed (SAD Appendix B.2).</summary>
public sealed record BatchReceipt(
    string BatchId,
    string OfficeId,
    long Sequence,
    string Status,
    int VoucherCount,
    int RowCount,
    decimal SumCash,
    string ContentHash,
    DateTimeOffset ReceivedAt);

/// <param name="IsDuplicate">True when the batch was already stored: the API answers 200 with the original receipt.</param>
public sealed record SubmitBatchResult(BatchReceipt Receipt, bool IsDuplicate);
