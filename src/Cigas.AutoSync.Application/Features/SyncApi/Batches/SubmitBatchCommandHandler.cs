using System.Globalization;
using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;
using FluentValidation;
using FluentValidation.Results;

namespace Cigas.AutoSync.Application.Features.SyncApi.Batches;

/// <summary>
/// Sync API pipeline after authentication and the request guard: validator, idempotency check,
/// staging writer (one transaction) and receipt builder (SAD 6.6.2 steps 3 to 6).
/// </summary>
internal sealed class SubmitBatchCommandHandler(
    IStagingDbContext db,
    IValidator<BatchPayload> validator,
    IContentHashCalculator contentHash,
    IAgentStatusTracker statusTracker,
    IDashboardNotifier notifier,
    ISriLankaClock clock,
    IRequestContext request,
    IOptions<SyncApiConfigurations> options,
    ILogger<SubmitBatchCommandHandler> logger)
    : ICommandHandler<SubmitBatchCommand, SubmitBatchResult>
{
    private readonly SyncApiSettings _settings = options.Value.SyncApi;

    public async Task<Result<SubmitBatchResult>> Handle(SubmitBatchCommand command, CancellationToken cancellationToken)
    {
        if (command.Body.Length == 0)
        {
            return BatchErrors.PayloadEmpty;
        }

        if (command.Body.Length > _settings.MaxPayloadBytes)
        {
            return BatchErrors.PayloadTooLarge(_settings.MaxPayloadBytes);
        }

        // Request guard: decompression with a size limit.
        byte[] json;
        byte[] payloadGz;
        if (command.IsGzip)
        {
            Result<byte[]> decompressed = PayloadReader.Decompress(command.Body, _settings.MaxDecompressedBytes);
            if (decompressed.IsFailure)
            {
                return decompressed.Error;
            }

            json = decompressed.Value;
            payloadGz = command.Body;
        }
        else
        {
            json = command.Body;
            payloadGz = PayloadReader.Compress(command.Body);
        }

        Result<BatchPayload> parsed = PayloadReader.Parse(json);
        if (parsed.IsFailure)
        {
            return parsed.Error;
        }

        BatchPayload payload = parsed.Value;

        // Authentication: payload officeId must match the certificate.
        if (!string.Equals(payload.OfficeId, command.CertificateOfficeId, StringComparison.Ordinal))
        {
            await LogRejectionAsync(payload, ErrorCodes.Batch.OfficeMismatch, cancellationToken);
            return BatchErrors.OfficeMismatch(payload.OfficeId);
        }

        // Validator.
        Result validation = await ValidateAsync(payload, cancellationToken);
        if (validation.IsFailure)
        {
            await LogRejectionAsync(payload, validation.Error.Description, cancellationToken);
            return validation.Error;
        }

        // Idempotency check.
        Batch? existing = await db.Batches.AsNoTracking().FirstOrDefaultAsync(b => b.BatchId == payload.BatchId, cancellationToken);
        if (existing is not null)
        {
            return await DuplicateOrConflictAsync(existing, payload, cancellationToken);
        }

        bool sequenceUsed = await db.Batches.AsNoTracking()
            .AnyAsync(b => b.OfficeId == payload.OfficeId && b.Sequence == payload.Sequence, cancellationToken);
        if (sequenceUsed)
        {
            await LogConflictAsync(payload, ErrorCodes.Batch.SequenceConflict, cancellationToken);
            return BatchErrors.SequenceConflict(payload.OfficeId, payload.Sequence);
        }

        // Staging writer: one transaction for header, vouchers, rows, sync log and summary tables.
        DateTime now = clock.UtcNow;
        Batch batch = BuildBatch(payload, payloadGz, now);

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.Batches.Add(batch);
            await RecordTallyAndStatusAsync(payload, batch, now, cancellationToken);
            db.AddSyncLog(now, SyncLogLevels.Info, SyncLogEvents.BatchReceived, payload.OfficeId,
                string.Format(CultureInfo.InvariantCulture, "{0} vouchers, {1} rows", batch.VoucherCount, batch.RowCount),
                request.RequestId, batch.BatchId);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (db.IsUniqueViolation(ex, out _))
            {
                // Another instance stored the same batch at the same time: the primary key lets only one insert succeed.
                await transaction.RollbackAsync(cancellationToken);
                db.ClearChangeTracker();
                Batch? winner = await db.Batches.AsNoTracking().FirstOrDefaultAsync(b => b.BatchId == payload.BatchId, cancellationToken);
                if (winner is not null)
                {
                    return await DuplicateOrConflictAsync(winner, payload, cancellationToken);
                }

                return BatchErrors.SequenceConflict(payload.OfficeId, payload.Sequence);
            }
        }

        ApplicationLog.BatchAccepted(logger, batch.BatchId, batch.OfficeId, batch.RowCount);
        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.BatchReceived, batch.OfficeId, payload.HeadOfficeId,
                new { batch.BatchId, batch.RowCount, batch.SumCash }, clock.Now),
            cancellationToken);

        // Receipt builder: only after the commit.
        return new SubmitBatchResult(BuildReceipt(batch), IsDuplicate: false);
    }

    private async Task<Result> ValidateAsync(BatchPayload payload, CancellationToken cancellationToken)
    {
        ValidationResult result = await validator.ValidateAsync(payload, cancellationToken);
        if (!result.IsValid)
        {
            return Result.Failure(new ValidationError(result.Errors
                .GroupBy(e => e.PropertyName, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray(), StringComparer.Ordinal)));
        }

        if (!_settings.SupportedSchemaVersions.Contains(payload.SchemaVersion, StringComparer.Ordinal))
        {
            return Result.Failure(BatchErrors.UnsupportedSchemaVersion(payload.SchemaVersion));
        }

        // Changes are only accepted when the summary and imprest account tally.
        if (payload.Tally.Status != TallyStatuses.Tallied)
        {
            return Result.Failure(BatchErrors.NotTallied(payload.Tally.Status));
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var seenVouchers = new HashSet<string>(StringComparer.Ordinal);
        foreach (BatchVoucherPayload voucher in payload.Vouchers)
        {
            if (!seenVouchers.Add(voucher.VovPIV))
            {
                errors[nameof(payload.Vouchers)] = [string.Format(CultureInfo.InvariantCulture, ErrorMessages.Batch.DuplicateVoucher, voucher.VovPIV)];
            }

            var seenLines = new HashSet<int>();
            foreach (BatchRowPayload row in voucher.Rows ?? [])
            {
                if (!seenLines.Add(row.Line))
                {
                    errors[nameof(payload.Vouchers)] = [string.Format(CultureInfo.InvariantCulture, ErrorMessages.Batch.DuplicateLine, voucher.VovPIV, row.Line)];
                }
            }
        }

        if (errors.Count > 0)
        {
            return Result.Failure(new ValidationError(errors));
        }

        // Recompute counts and totals.
        List<BatchRowPayload> rows = payload.Vouchers.SelectMany(v => v.Rows ?? []).ToList();
        var mismatches = new List<string>();
        if (payload.Control.VoucherCount != payload.Vouchers.Count)
        {
            mismatches.Add(ErrorMessages.Batch.VoucherCount);
        }

        if (payload.Control.RowCount != rows.Count)
        {
            mismatches.Add(ErrorMessages.Batch.RowCount);
        }

        if (payload.Control.SumCash != rows.Sum(r => r.Cash))
        {
            mismatches.Add(ErrorMessages.Batch.SumCash);
        }

        if (payload.Control.SumTotal != rows.Sum(r => r.Total))
        {
            mismatches.Add(ErrorMessages.Batch.SumTotal);
        }

        if (mismatches.Count > 0)
        {
            return Result.Failure(BatchErrors.ControlTotalsMismatch(string.Join(", ", mismatches)));
        }

        // Recompute the content hash.
        return contentHash.Matches(payload.ContentHash, payload.Vouchers)
            ? Result.Success()
            : Result.Failure(BatchErrors.ContentHashMismatch);
    }

    private async Task<Result<SubmitBatchResult>> DuplicateOrConflictAsync(Batch existing, BatchPayload payload, CancellationToken cancellationToken)
    {
        if (string.Equals(existing.ContentHash, payload.ContentHash, StringComparison.OrdinalIgnoreCase)
            && existing.OfficeId == payload.OfficeId)
        {
            db.AddSyncLog(clock.UtcNow, SyncLogLevels.Info, SyncLogEvents.BatchDuplicate, payload.OfficeId, null, request.RequestId, payload.BatchId);
            await db.SaveChangesAsync(cancellationToken);
            ApplicationLog.BatchDuplicate(logger, payload.BatchId, payload.OfficeId);
            return new SubmitBatchResult(BuildReceipt(existing), IsDuplicate: true);
        }

        await LogConflictAsync(payload, ErrorCodes.Batch.HashConflict, cancellationToken);
        return BatchErrors.HashConflict(payload.BatchId);
    }

    private async Task RecordTallyAndStatusAsync(BatchPayload payload, Batch batch, DateTime now, CancellationToken cancellationToken)
    {
        DateTime checkedAt = payload.Tally.CheckedAt.UtcDateTime;
        DateOnly businessDate = clock.ToBusinessDate(now);

        AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(payload.OfficeId, cancellationToken);
        AgentDailyStat daily = await statusTracker.GetOrAddDailyAsync(payload.OfficeId, businessDate, cancellationToken);

        bool tallyKnown = await db.TallyChecks.AnyAsync(t => t.OfficeId == payload.OfficeId && t.CheckedAt == checkedAt, cancellationToken);
        if (!tallyKnown)
        {
            db.TallyChecks.Add(new TallyCheck
            {
                OfficeId = payload.OfficeId,
                CheckedAt = checkedAt,
                Status = payload.Tally.Status,
                SummaryBalance = payload.Tally.SummaryBalance,
                ImprestBalance = payload.Tally.ImprestBalance,
                Difference = payload.Tally.SummaryBalance - payload.Tally.ImprestBalance,
                IsDayEnd = payload.Tally.IsFinal,
                Source = TallyCheckSources.Batch,
                ReceivedAt = now
            });
        }

        statusTracker.ApplyTally(status, daily, payload.Tally.Status, checkedAt, payload.Tally.IsFinal,
            payload.Tally.SummaryBalance, payload.Tally.ImprestBalance, payload.Tally.SummaryBalance - payload.Tally.ImprestBalance);

        status.LastBatchId = batch.BatchId;
        status.LastBatchStatus = batch.Status;
        status.LastBatchReceivedAt = now;
        status.LastSyncAt = now;
        status.LastContactAt = now;
        status.PendingCount = 0;
        status.FailedAttempts = 0;
        status.FlagRejected = false;
        status.AgentVersion = payload.AgentVersion ?? status.AgentVersion;
        statusTracker.Refresh(status, now);

        daily.BatchesReceived++;
        daily.RowsReceived += batch.RowCount;
        daily.UpdatedAt = now;
    }

    private Batch BuildBatch(BatchPayload payload, byte[] payloadGz, DateTime now)
    {
        var batch = new Batch
        {
            BatchId = payload.BatchId,
            OfficeId = payload.OfficeId,
            FinYear = payload.FinYear,
            Sequence = payload.Sequence,
            SchemaVersion = payload.SchemaVersion,
            AgentVersion = payload.AgentVersion,
            VoucherCount = payload.Control.VoucherCount,
            RowCount = payload.Control.RowCount,
            SumCash = payload.Control.SumCash,
            SumTotal = payload.Control.SumTotal,
            ContentHash = payload.ContentHash,
            TallyStatus = payload.Tally.Status,
            ExtractedAt = payload.ExtractedAt.UtcDateTime,
            Status = BatchStatuses.Accepted,
            ChangedCount = payload.Vouchers.Count,
            ReceivedAt = now,
            RequestId = request.RequestId,
            PayloadGz = payloadGz
        };

        foreach (BatchVoucherPayload voucher in payload.Vouchers)
        {
            IReadOnlyList<BatchRowPayload> rows = voucher.Rows ?? [];
            var entity = new BatchVoucher
            {
                BatchId = batch.BatchId,
                VovPiv = voucher.VovPIV,
                Op = voucher.Op,
                Hash = voucher.Hash,
                LineCount = rows.Count,
                Total = rows.Sum(r => r.Total)
            };

            foreach (BatchRowPayload row in rows)
            {
                entity.BatchRows.Add(new BatchRow
                {
                    BatchId = batch.BatchId,
                    VovPiv = voucher.VovPIV,
                    LineNo = row.Line,
                    Date = row.Date,
                    Type = row.Type,
                    ImpNo = row.ImpNo,
                    BankCode = row.BankCode,
                    Receipt = row.Receipt,
                    Whom = row.Whom,
                    AccCode = row.AccCode,
                    Rp = row.Rp,
                    Cash = row.Cash,
                    ChequeNo = row.ChequeNo,
                    Realaized = row.Realaized,
                    RelDate = row.RelDate,
                    Slips = row.Slips,
                    Total = row.Total,
                    Month = row.Month,
                    Description = row.Description,
                    ImpType = row.ImpType
                });
            }

            batch.BatchVouchers.Add(entity);
        }

        return batch;
    }

    private BatchReceipt BuildReceipt(Batch batch) => new(
        batch.BatchId,
        batch.OfficeId,
        batch.Sequence,
        BatchStatusNames.FromStatus(batch.Status),
        batch.VoucherCount,
        batch.RowCount,
        batch.SumCash,
        batch.ContentHash,
        clock.ToLocal(batch.ReceivedAt));

    private async Task LogRejectionAsync(BatchPayload payload, string reason, CancellationToken cancellationToken)
    {
        ApplicationLog.BatchRejected(logger, payload.BatchId, payload.OfficeId, reason);
        if (await db.AgentRegistries.AnyAsync(a => a.OfficeId == payload.OfficeId, cancellationToken))
        {
            await MarkRejectedFlagAsync(payload.OfficeId, cancellationToken);
        }

        db.AddSyncLog(clock.UtcNow, SyncLogLevels.Warning, SyncLogEvents.BatchRejected, NullIfEmpty(payload.OfficeId), reason, request.RequestId, NullIfEmpty(payload.BatchId));
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task LogConflictAsync(BatchPayload payload, string reason, CancellationToken cancellationToken)
    {
        ApplicationLog.BatchConflict(logger, payload.BatchId, payload.OfficeId, reason);
        await MarkRejectedFlagAsync(payload.OfficeId, cancellationToken);
        db.AddSyncLog(clock.UtcNow, SyncLogLevels.Error, SyncLogEvents.BatchConflict, payload.OfficeId, reason, request.RequestId, payload.BatchId);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task MarkRejectedFlagAsync(string officeId, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(officeId, cancellationToken);
        AgentDailyStat daily = await statusTracker.GetOrAddDailyAsync(officeId, clock.ToBusinessDate(now), cancellationToken);
        status.FlagRejected = true;
        status.LastContactAt = now;
        status.UpdatedAt = now;
        daily.BatchesRejected++;
        daily.LastFailureAt = now;
        daily.UpdatedAt = now;
    }

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

}
