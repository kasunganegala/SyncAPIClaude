using Cigas.AutoSync.Application.Logging;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.Dashboard.Actions;

/// <summary>POST /api/v1/dashboard/agents/actions/bulk: up to 200 offices; ineligible rows are skipped and listed.</summary>
public sealed record PostBulkActionCommand(IReadOnlyList<string> OfficeIds, string Action, string? Reason) : ICommand<BulkActionResponse>;

internal sealed class PostBulkActionCommandValidator : AbstractValidator<PostBulkActionCommand>
{
    public PostBulkActionCommandValidator(IOptions<SyncApiConfigurations> options)
    {
        int limit = options.Value.Dashboard.BulkActionLimit;
        RuleFor(c => c.OfficeIds).NotEmpty().WithMessage(ErrorMessages.General.Required)
            .Must(ids => ids.Count <= limit)
            .WithMessage(string.Format(System.Globalization.CultureInfo.InvariantCulture, ErrorMessages.Dashboard.BulkLimitExceeded, limit));
        RuleFor(c => c.Action).Must(DashboardActions.Postable.Contains).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(c => c.Reason).NotEmpty().When(c => c.Action != DashboardActions.CheckStatus)
            .WithMessage(ErrorMessages.Dashboard.ReasonRequired)
            .MaximumLength(500).WithMessage(ErrorMessages.General.MaxLength);
    }
}

internal sealed class PostBulkActionCommandHandler(
    IDashboardActionRunner runner,
    IStagingDbContext db,
    IUserContext user,
    ILogger<PostBulkActionCommandHandler> logger)
    : ICommandHandler<PostBulkActionCommand, BulkActionResponse>
{
    public async Task<Result<BulkActionResponse>> Handle(PostBulkActionCommand command, CancellationToken cancellationToken)
    {
        var accepted = new List<BulkAccepted>();
        var skipped = new List<BulkSkipped>();

        foreach (string officeId in command.OfficeIds.Distinct(StringComparer.Ordinal))
        {
            // Bulk Check status queues PINGs without waiting for each reply.
            Result<AgentActionResponse> result = await runner.RunAsync(officeId, command.Action, command.Reason, waitForPing: false, cancellationToken);
            if (result.IsSuccess)
            {
                accepted.Add(new BulkAccepted(officeId, result.Value.CommandId));
            }
            else
            {
                skipped.Add(new BulkSkipped(officeId, result.Error.Description));
                db.ClearChangeTracker();
            }
        }

        ApplicationLog.BulkActionCompleted(logger, command.Action, user.UserName, accepted.Count, skipped.Count);
        return new BulkActionResponse(command.Action, accepted, skipped);
    }
}
