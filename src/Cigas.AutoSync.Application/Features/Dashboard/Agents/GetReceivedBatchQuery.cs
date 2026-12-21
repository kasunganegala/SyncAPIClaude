using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Dashboard.Agents;

/// <summary>GET /api/v1/dashboard/agents/{officeId}/received-batch: data for the Check dialog (SAD 6.8.4).</summary>
public sealed record GetReceivedBatchQuery(string OfficeId) : IQuery<ReceivedBatchResponse>;

/// <param name="EngineState">Sync Engine state: QUEUED, PROCESSING, HELD or REJECTED.</param>
/// <param name="QueuePosition">Accepted batches (all offices) received before this one; null when not queued.</param>
/// <param name="CanRequestReprocess">True when the batch is held or rejected.</param>
public sealed record ReceivedBatchResponse(
    string BatchId,
    long Sequence,
    DateTimeOffset ReceivedAt,
    int RowCount,
    decimal SumCash,
    string EngineState,
    string? Reason,
    int? QueuePosition,
    bool CanRequestReprocess);

public static class EngineStates
{
    public const string Queued = "QUEUED";
    public const string Processing = "PROCESSING";
    public const string Held = "HELD";
    public const string Rejected = "REJECTED";
}

internal sealed class GetReceivedBatchQueryHandler(IStagingDbContext db, IOfficeScope scope, ISriLankaClock clock)
    : IQueryHandler<GetReceivedBatchQuery, ReceivedBatchResponse>
{
    public async Task<Result<ReceivedBatchResponse>> Handle(GetReceivedBatchQuery query, CancellationToken cancellationToken)
    {
        Result<AgentRegistry> registry = await scope.EnsureAsync(query.OfficeId, cancellationToken);
        if (registry.IsFailure)
        {
            return registry.Error;
        }

        Batch? batch = await db.Batches.AsNoTracking()
            .Where(b => b.OfficeId == query.OfficeId && b.Status != BatchStatuses.Applied)
            .OrderBy(b => b.Sequence)
            .FirstOrDefaultAsync(cancellationToken);
        if (batch is null)
        {
            return DashboardErrors.NoReceivedBatch(query.OfficeId);
        }

        // A later batch of an office waits while an earlier one is rejected (held, SAD 6.7.3).
        bool heldBehindRejected = batch.Status == BatchStatuses.Accepted && await db.Batches.AnyAsync(
            b => b.OfficeId == query.OfficeId && b.Status == BatchStatuses.Rejected && b.Sequence < batch.Sequence, cancellationToken);

        string state = batch.Status switch
        {
            BatchStatuses.Rejected => EngineStates.Rejected,
            BatchStatuses.Processing => EngineStates.Processing,
            _ when heldBehindRejected => EngineStates.Held,
            _ => EngineStates.Queued
        };

        int? position = state == EngineStates.Queued
            ? await db.Batches.CountAsync(b => b.Status == BatchStatuses.Accepted && b.ReceivedAt < batch.ReceivedAt, cancellationToken) + 1
            : null;

        return new ReceivedBatchResponse(batch.BatchId, batch.Sequence, clock.ToLocal(batch.ReceivedAt), batch.RowCount, batch.SumCash,
            state, batch.RejectReason, position, state is EngineStates.Held or EngineStates.Rejected);
    }
}
