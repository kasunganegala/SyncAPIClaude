using FluentValidation;

namespace Cigas.AutoSync.Application.Features.SyncApi.Heartbeats;

internal sealed class RecordHeartbeatCommandValidator : AbstractValidator<RecordHeartbeatCommand>
{
    public RecordHeartbeatCommandValidator()
    {
        RuleFor(c => c.OfficeId).NotEmpty().WithMessage(ErrorMessages.General.Required);
        RuleFor(c => c.Request).NotNull().WithMessage(ErrorMessages.General.Required);
        RuleFor(c => c.Request.PendingCount).GreaterThanOrEqualTo(0).WithMessage(ErrorMessages.General.MustNotBeNegative);
        RuleFor(c => c.Request.FailedAttempts).GreaterThanOrEqualTo(0).WithMessage(ErrorMessages.General.MustNotBeNegative);
        RuleFor(c => c.Request.AgentVersion).MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
        RuleFor(c => c.Request.Tally!.Status)
            .Must(TallyStatuses.All.Contains).When(c => c.Request.Tally is not null)
            .WithMessage(ErrorMessages.General.InvalidValue);
        RuleForEach(c => c.Request.CommandResults).ChildRules(reply =>
        {
            reply.RuleFor(r => r.CommandId).NotEmpty().WithMessage(ErrorMessages.General.Required);
            reply.RuleFor(r => r.Status)
                .Must(s => s is AgentMessageTypes.Ack or AgentMessageTypes.Nack)
                .WithMessage(ErrorMessages.General.InvalidValue);
        });
    }
}
