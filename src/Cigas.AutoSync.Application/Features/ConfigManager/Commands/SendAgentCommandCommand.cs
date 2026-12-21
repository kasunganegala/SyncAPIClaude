using Cigas.AutoSync.Application.Services;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Commands;

/// <summary>POST /api/v1/agents/{id}/commands: send a command to one agent.</summary>
public sealed record SendAgentCommandCommand(string OfficeId, string Type, CommandOptions Options, string? Reason)
    : ICommand<CommandQueuedResponse>;

internal sealed class SendAgentCommandCommandValidator : AbstractValidator<SendAgentCommandCommand>
{
    public SendAgentCommandCommandValidator()
    {
        RuleFor(c => c.OfficeId).NotEmpty().WithMessage(ErrorMessages.General.Required);
        RuleFor(c => c.Type).Must(CommandTypes.All.Contains).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(c => c.Reason).NotEmpty().When(c => c.Type != CommandTypes.Ping).WithMessage(ErrorMessages.Dashboard.ReasonRequired)
            .MaximumLength(500).WithMessage(ErrorMessages.General.MaxLength);
    }
}

internal sealed class SendAgentCommandCommandHandler(ICommandIssuer issuer)
    : ICommandHandler<SendAgentCommandCommand, CommandQueuedResponse>
{
    public async Task<Result<CommandQueuedResponse>> Handle(SendAgentCommandCommand command, CancellationToken cancellationToken)
    {
        Result<Command> issued = await issuer.IssueAsync(
            command.OfficeId, command.Type, command.Options, command.Reason, AuditActions.CommandRequested, cancellationToken);

        return issued.IsFailure
            ? issued.Error
            : new CommandQueuedResponse(issued.Value.CommandId, issued.Value.OfficeId, issued.Value.Type, issued.Value.Status);
    }
}
