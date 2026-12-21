using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Commands;

/// <summary>POST /api/v1/commands/broadcast: send a command to all agents or a head office group (Administrator).</summary>
public sealed record BroadcastCommandCommand(string Type, string? HeadOfficeId, CommandOptions Options, string? Reason)
    : ICommand<BroadcastQueuedResponse>;

internal sealed class BroadcastCommandCommandValidator : AbstractValidator<BroadcastCommandCommand>
{
    public BroadcastCommandCommandValidator()
    {
        RuleFor(c => c.Type).Must(CommandTypes.All.Contains).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(c => c.Reason).NotEmpty().WithMessage(ErrorMessages.Dashboard.ReasonRequired)
            .MaximumLength(500).WithMessage(ErrorMessages.General.MaxLength);
    }
}

internal sealed class BroadcastCommandCommandHandler(
    IStagingDbContext db,
    ICommandPayloadFactory payloadFactory,
    ICommandQueue commandQueue,
    IDashboardNotifier notifier,
    IUserContext user,
    IRequestContext request,
    ISriLankaClock clock,
    ILogger<BroadcastCommandCommandHandler> logger)
    : ICommandHandler<BroadcastCommandCommand, BroadcastQueuedResponse>
{
    public async Task<Result<BroadcastQueuedResponse>> Handle(BroadcastCommandCommand command, CancellationToken cancellationToken)
    {
        if (user.Role != DashboardRoles.Administrator || !payloadFactory.RoleCanSend(user.Role, command.Type))
        {
            return CommandErrors.NotAllowed(command.Type);
        }

        IQueryable<AgentRegistry> targets = db.AgentRegistries.AsNoTracking().Where(a => a.Status == AgentRegistryStatuses.Active);
        if (!string.IsNullOrWhiteSpace(command.HeadOfficeId))
        {
            targets = targets.Where(a => a.HeadOfficeId == command.HeadOfficeId);
        }

        List<string> officeIds = await targets.Select(a => a.OfficeId).ToListAsync(cancellationToken);
        if (officeIds.Count == 0)
        {
            return CommandErrors.NoTargets;
        }

        DateTime now = clock.UtcNow;
        Guid broadcastId = Guid.CreateVersion7();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (string officeId in officeIds)
        {
            Result<System.Text.Json.JsonElement?> payload = await payloadFactory.BuildAsync(officeId, command.Type, command.Options, cancellationToken);
            if (payload.IsFailure)
            {
                return payload.Error;
            }

            commandQueue.Enqueue(officeId, command.Type, payload.Value, user.UserName, command.Reason, broadcastId);
        }

        db.AddAudit(now, user.UserName, AuditActions.BroadcastRequested, AuditTargetTypes.Broadcast, broadcastId.ToString(), null,
            null, new { type = command.Type, headOfficeId = command.HeadOfficeId, count = officeIds.Count, command.Options },
            command.Reason, CommandStatuses.Pending, request);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        ApplicationLog.BroadcastQueued(logger, broadcastId, command.Type, officeIds.Count, user.UserName);
        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.CommandStatusChanged, null, command.HeadOfficeId,
                new { broadcastId, command.Type, count = officeIds.Count }, clock.Now),
            cancellationToken);

        return new BroadcastQueuedResponse(broadcastId, command.Type, officeIds.Count);
    }
}
