using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Dashboard.Agents;

/// <summary>GET /api/v1/dashboard/agents/{officeId}: batches, heartbeats, receipts, tally checks and commands (SAD 6.8.3).</summary>
public sealed record GetAgentDetailQuery(string OfficeId) : IQuery<AgentDetailResponse>;

public sealed record AgentDetailResponse(
    AgentListItem Agent,
    AgentRegistryInfo Registry,
    AgentLiveStatus Status,
    IReadOnlyList<BatchSummary> Batches,
    IReadOnlyList<HeartbeatSummary> Heartbeats,
    IReadOnlyList<TallyCheckSummary> TallyChecks,
    IReadOnlyList<CommandSummary> Commands,
    IReadOnlyList<ChangedVoucher> ChangedAfterSync);

public sealed record AgentRegistryInfo(
    string Status,
    string Transport,
    DateTimeOffset? EnrolledAt,
    DateTimeOffset? CertificateExpiresAt,
    DateTimeOffset? LastConnectedAt,
    string? LastDisconnectReason,
    string? LastRemoteIp);

public sealed record AgentLiveStatus(
    DateTimeOffset? ConnectedSince,
    DateTimeOffset? LastHeartbeatAt,
    DateTimeOffset? LastContactAt,
    int PendingCount,
    int FailedAttempts,
    string? LastError,
    string? LatestTallyStatus,
    DateTimeOffset? LatestTallyCheckedAt,
    decimal? SummaryBalance,
    decimal? ImprestBalance,
    decimal? Difference,
    DateTimeOffset? LastTalliedAt,
    DateOnly? DayClosedDate,
    int? ConfigVersion);

/// <summary>A batch with its receipt values.</summary>
public sealed record BatchSummary(
    string BatchId, long Sequence, int FinYear, string Status, int VoucherCount, int RowCount, decimal SumCash,
    string ContentHash, DateTimeOffset ReceivedAt, DateTimeOffset? AppliedAt, string? RejectReason);

public sealed record HeartbeatSummary(
    DateTimeOffset ReceivedAt, string? AgentVersion, int PendingCount, int FailedAttempts, string? LastError, string? TallyStatus, bool Stopping);

public sealed record TallyCheckSummary(
    DateTimeOffset CheckedAt, string Status, decimal? SummaryBalance, decimal? ImprestBalance, decimal? Difference, bool IsDayEnd, string Source);

public sealed record CommandSummary(
    Guid CommandId, string Type, string Status, string RequestedBy, DateTimeOffset RequestedAt, DateTimeOffset? CompletedAt, string? Result, string? Reason);

/// <summary>A voucher sent again after it was first synced (replaced or deleted).</summary>
public sealed record ChangedVoucher(string VovPIV, string ChangeType, string BatchId, DateTimeOffset ReceivedAt, decimal Total);

internal sealed class GetAgentDetailQueryHandler(
    IStagingDbContext db,
    IOfficeScope scope,
    IUserContext user,
    ISriLankaClock clock)
    : IQueryHandler<GetAgentDetailQuery, AgentDetailResponse>
{
    private const int HistoryRows = 20;
    private const int ChangedRows = 50;

    public async Task<Result<AgentDetailResponse>> Handle(GetAgentDetailQuery query, CancellationToken cancellationToken)
    {
        Result<AgentRegistry> registry = await scope.EnsureAsync(query.OfficeId, cancellationToken);
        if (registry.IsFailure)
        {
            return registry.Error;
        }

        string officeId = query.OfficeId;
        VAgentOverview overview = await db.VAgentOverviews.AsNoTracking().FirstAsync(a => a.OfficeId == officeId, cancellationToken);
        AgentStatusCurrent? status = await db.AgentStatusCurrents.AsNoTracking().FirstOrDefaultAsync(s => s.OfficeId == officeId, cancellationToken);

        List<Batch> batches = await db.Batches.AsNoTracking()
            .Where(b => b.OfficeId == officeId)
            .OrderByDescending(b => b.Sequence)
            .Take(HistoryRows)
            .Select(b => new Batch
            {
                BatchId = b.BatchId, Sequence = b.Sequence, FinYear = b.FinYear, Status = b.Status,
                VoucherCount = b.VoucherCount, RowCount = b.RowCount, SumCash = b.SumCash, ContentHash = b.ContentHash,
                ReceivedAt = b.ReceivedAt, AppliedAt = b.AppliedAt, RejectReason = b.RejectReason
            })
            .ToListAsync(cancellationToken);

        List<Heartbeat> heartbeats = await db.Heartbeats.AsNoTracking()
            .Where(h => h.OfficeId == officeId).OrderByDescending(h => h.ReceivedAt).Take(HistoryRows).ToListAsync(cancellationToken);

        List<TallyCheck> tallies = await db.TallyChecks.AsNoTracking()
            .Where(t => t.OfficeId == officeId).OrderByDescending(t => t.CheckedAt).Take(HistoryRows).ToListAsync(cancellationToken);

        List<Command> commands = await db.Commands.AsNoTracking()
            .Where(c => c.OfficeId == officeId).OrderByDescending(c => c.RequestedAt).Take(HistoryRows).ToListAsync(cancellationToken);

        // Vouchers that were sent again after their first sync (replaced or deleted).
        var changed = await (
                from v in db.BatchVouchers.AsNoTracking()
                join b in db.Batches.AsNoTracking() on v.BatchId equals b.BatchId
                where b.OfficeId == officeId
                      && db.BatchVouchers.Any(p => p.VovPiv == v.VovPiv && p.BatchId != v.BatchId
                                                   && p.Batch.OfficeId == officeId && p.Batch.Sequence < b.Sequence)
                orderby b.Sequence descending
                select new { v.VovPiv, v.Op, v.BatchId, b.ReceivedAt, v.Total })
            .Take(ChangedRows)
            .ToListAsync(cancellationToken);

        AgentRegistry r = registry.Value;
        return new AgentDetailResponse(
            GetAgentsQueryHandler.ToItem(overview, user.Role, clock),
            new AgentRegistryInfo(r.Status, r.Transport, clock.ToLocal(r.EnrolledAt), clock.ToLocal(r.CertExpiresAt),
                clock.ToLocal(r.LastConnectedAt), r.LastDisconnectReason, r.LastRemoteIp),
            new AgentLiveStatus(
                clock.ToLocal(status?.ConnectedSince), clock.ToLocal(status?.LastHeartbeatAt), clock.ToLocal(status?.LastContactAt),
                status?.PendingCount ?? 0, status?.FailedAttempts ?? 0, status?.LastError, status?.LatestTallyStatus,
                clock.ToLocal(status?.LatestTallyCheckedAt), status?.SummaryBalance, status?.ImprestBalance, status?.Difference,
                clock.ToLocal(status?.LastTalliedAt), status?.DayClosedDate, status?.ConfigVersion),
            batches.Select(b => new BatchSummary(b.BatchId, b.Sequence, b.FinYear, b.Status, b.VoucherCount, b.RowCount, b.SumCash,
                b.ContentHash, clock.ToLocal(b.ReceivedAt), clock.ToLocal(b.AppliedAt), b.RejectReason)).ToList(),
            heartbeats.Select(h => new HeartbeatSummary(clock.ToLocal(h.ReceivedAt), h.AgentVersion, h.PendingCount, h.FailedAttempts,
                h.LastError, h.TallyStatus, h.Stopping)).ToList(),
            tallies.Select(t => new TallyCheckSummary(clock.ToLocal(t.CheckedAt), t.Status, t.SummaryBalance, t.ImprestBalance,
                t.Difference, t.IsDayEnd, t.Source)).ToList(),
            commands.Select(c => new CommandSummary(c.CommandId, c.Type, c.Status, c.RequestedBy, clock.ToLocal(c.RequestedAt),
                clock.ToLocal(c.CompletedAt), c.Result, c.Reason)).ToList(),
            changed.Select(c => new ChangedVoucher(c.VovPiv, c.Op == VoucherOperations.Delete ? VoucherOperations.Delete : ChangeTypes.Replaced,
                c.BatchId, clock.ToLocal(c.ReceivedAt), c.Total)).ToList());
    }
}

public static class ChangeTypes
{
    public const string Replaced = "REPLACED";
}
