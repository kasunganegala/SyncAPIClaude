using FluentValidation;

namespace Cigas.AutoSync.Application.Features.Dashboard.Actions;

/// <summary>POST /api/v1/dashboard/agents/{officeId}/actions: body {action, reason}.</summary>
public sealed record PostAgentActionCommand(string OfficeId, string Action, string? Reason) : ICommand<AgentActionResponse>;

internal sealed class PostAgentActionCommandValidator : AbstractValidator<PostAgentActionCommand>
{
    public PostAgentActionCommandValidator()
    {
        RuleFor(c => c.OfficeId).NotEmpty().WithMessage(ErrorMessages.General.Required);
        RuleFor(c => c.Action).Must(DashboardActions.Postable.Contains).WithMessage(ErrorMessages.General.InvalidValue);

        // Each action needs a reason, except Check status (SAD 6.8.4).
        RuleFor(c => c.Reason).NotEmpty().When(c => c.Action != DashboardActions.CheckStatus)
            .WithMessage(ErrorMessages.Dashboard.ReasonRequired)
            .MaximumLength(500).WithMessage(ErrorMessages.General.MaxLength);
    }
}

internal sealed class PostAgentActionCommandHandler(IDashboardActionRunner runner)
    : ICommandHandler<PostAgentActionCommand, AgentActionResponse>
{
    public Task<Result<AgentActionResponse>> Handle(PostAgentActionCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.OfficeId, command.Action, command.Reason, waitForPing: true, cancellationToken);
}
