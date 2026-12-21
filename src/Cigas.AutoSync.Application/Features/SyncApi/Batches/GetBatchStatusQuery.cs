namespace Cigas.AutoSync.Application.Features.SyncApi.Batches;

/// <summary>GET /api/v1/batches/{batchId}: status of one batch, only for the caller's own office.</summary>
public sealed record GetBatchStatusQuery(string OfficeId, string BatchId) : IQuery<BatchStatusResponse>;

public sealed record BatchStatusResponse(string BatchId, string Status, string? RejectReason, DateTimeOffset? AppliedAt, BatchReceipt Receipt);

internal sealed class GetBatchStatusQueryHandler(IStagingDbContext db, ISriLankaClock clock)
    : IQueryHandler<GetBatchStatusQuery, BatchStatusResponse>
{
    public async Task<Result<BatchStatusResponse>> Handle(GetBatchStatusQuery query, CancellationToken cancellationToken)
    {
        var batch = await db.Batches.AsNoTracking()
            .Where(b => b.BatchId == query.BatchId && b.OfficeId == query.OfficeId)
            .Select(b => new
            {
                b.BatchId, b.OfficeId, b.Sequence, b.Status, b.RejectReason, b.AppliedAt,
                b.VoucherCount, b.RowCount, b.SumCash, b.ContentHash, b.ReceivedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (batch is null)
        {
            return BatchErrors.NotFound(query.BatchId);
        }

        string status = BatchStatusNames.FromStatus(batch.Status);
        var receipt = new BatchReceipt(batch.BatchId, batch.OfficeId, batch.Sequence, status, batch.VoucherCount,
            batch.RowCount, batch.SumCash, batch.ContentHash, clock.ToLocal(batch.ReceivedAt));

        return new BatchStatusResponse(batch.BatchId, status, batch.RejectReason, clock.ToLocal(batch.AppliedAt), receipt);
    }
}
