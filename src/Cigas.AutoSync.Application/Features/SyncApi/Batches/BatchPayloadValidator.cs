using FluentValidation;

namespace Cigas.AutoSync.Application.Features.SyncApi.Batches;

/// <summary>Schema, data type and voucher structure checks (SAD 6.6.2 step 3).</summary>
internal sealed class BatchPayloadValidator : AbstractValidator<BatchPayload>
{
    public BatchPayloadValidator()
    {
        RuleFor(p => p.SchemaVersion).NotEmpty().WithMessage(ErrorMessages.General.Required);
        RuleFor(p => p.BatchId).NotEmpty().WithMessage(ErrorMessages.General.Required)
            .MaximumLength(50).WithMessage(ErrorMessages.General.MaxLength);
        RuleFor(p => p.OfficeId).NotEmpty().WithMessage(ErrorMessages.General.Required)
            .MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
        RuleFor(p => p.Sequence).GreaterThan(0).WithMessage(ErrorMessages.General.MustBePositive);
        RuleFor(p => p.FinYear).InclusiveBetween(2000, 2100).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(p => p.ExtractedAt).NotEmpty().WithMessage(ErrorMessages.General.Required);
        RuleFor(p => p.ContentHash).NotEmpty().WithMessage(ErrorMessages.General.Required)
            .MaximumLength(80).WithMessage(ErrorMessages.General.MaxLength);
        RuleFor(p => p.OfficeType!)
            .Must(OfficeTypes.All.Contains).When(p => p.OfficeType is not null)
            .WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(p => p.Tally.Status)
            .Must(TallyStatuses.All.Contains).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(p => p.Control.VoucherCount).GreaterThanOrEqualTo(0).WithMessage(ErrorMessages.General.MustNotBeNegative);
        RuleFor(p => p.Control.RowCount).GreaterThanOrEqualTo(0).WithMessage(ErrorMessages.General.MustNotBeNegative);

        RuleForEach(p => p.Vouchers).ChildRules(voucher =>
        {
            voucher.RuleFor(v => v.VovPIV).NotEmpty().WithMessage(ErrorMessages.General.Required)
                .MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
            voucher.RuleFor(v => v.Op)
                .Must(op => op is VoucherOperations.Upsert or VoucherOperations.Delete)
                .WithMessage(ErrorMessages.General.InvalidValue);
            voucher.RuleFor(v => v.Hash).NotEmpty().When(v => v.Op == VoucherOperations.Upsert)
                .WithMessage(ErrorMessages.General.Required);
            voucher.RuleFor(v => v.Rows)
                .Must(rows => rows is { Count: > 0 }).When(v => v.Op == VoucherOperations.Upsert)
                .WithMessage(v => string.Format(System.Globalization.CultureInfo.InvariantCulture, ErrorMessages.Batch.UpsertWithoutRows, v.VovPIV));
            voucher.RuleFor(v => v.Rows)
                .Must(rows => rows is null || rows.Count == 0).When(v => v.Op == VoucherOperations.Delete)
                .WithMessage(v => string.Format(System.Globalization.CultureInfo.InvariantCulture, ErrorMessages.Batch.DeleteWithRows, v.VovPIV));
            voucher.RuleForEach(v => v.Rows).ChildRules(row =>
            {
                row.RuleFor(r => r.Line).GreaterThan(0).WithMessage(ErrorMessages.General.MustBePositive);
                row.RuleFor(r => r.Month).InclusiveBetween(1, 12).WithMessage(ErrorMessages.General.InvalidValue);
                row.RuleFor(r => r.Date).NotEmpty().WithMessage(ErrorMessages.General.Required);
                row.RuleFor(r => r.Type).MaximumLength(5).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.ImpNo).MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.BankCode).MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.Receipt).MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.Whom).MaximumLength(100).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.AccCode).MaximumLength(100).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.Rp).MaximumLength(2).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.ChequeNo).MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.Realaized).MaximumLength(2).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.Slips).MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.Description).MaximumLength(500).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.ImpType).MaximumLength(5).WithMessage(ErrorMessages.General.MaxLength);
                row.RuleFor(r => r.Cash).PrecisionScale(18, 2, true).WithMessage(ErrorMessages.General.InvalidValue);
                row.RuleFor(r => r.Total).PrecisionScale(18, 2, true).WithMessage(ErrorMessages.General.InvalidValue);
            });
        });
    }
}
