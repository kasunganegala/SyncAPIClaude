namespace Cigas.AutoSync.Application.Services;

/// <summary>
/// Issues one command on behalf of the signed-in user: checks role, office scope and agent state,
/// builds the payload, queues it, records the audit entry and the pending command on the dashboard row.
/// </summary>
public interface ICommandIssuer
{
    Task<Result<Command>> IssueAsync(
        string officeId,
        string commandType,
        CommandOptions options,
        string? reason,
        string auditAction,
        CancellationToken cancellationToken);
}

internal sealed class CommandIssuer(
    IStagingDbContext db,
    IOfficeScope scope,
    ICommandPayloadFactory payloadFactory,
    ICommandQueue commandQueue,
    IAgentStatusTracker statusTracker,
    IDashboardNotifier notifier,
    IUserContext user,
    IRequestContext request,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> settings) : ICommandIssuer
{
    public async Task<Result<Command>> IssueAsync(
        string officeId,
        string commandType,
        CommandOptions options,
        string? reason,
        string auditAction,
        CancellationToken cancellationToken)
    {
        if (!payloadFactory.RoleCanSend(user.Role, commandType))
        {
            return CommandErrors.NotAllowed(commandType);
        }

        Result<AgentRegistry> agent = await scope.EnsureAsync(officeId, cancellationToken);
        if (agent.IsFailure)
        {
            return agent.Error;
        }

        if (agent.Value.Status == AgentRegistryStatuses.Revoked)
        {
            return AgentErrors.Revoked(officeId);
        }

        if (agent.Value.Status == AgentRegistryStatuses.Inactive)
        {
            return AgentErrors.Inactive(officeId);
        }

        int pending = await db.Commands.CountAsync(
            c => c.OfficeId == officeId && c.Status == CommandStatuses.Pending, cancellationToken);
        if (pending >= settings.Value.ConfigManager.MaxPendingCommandsPerOffice)
        {
            return AgentErrors.NotConnected(officeId);
        }

        Result<System.Text.Json.JsonElement?> payload = await payloadFactory.BuildAsync(officeId, commandType, options, cancellationToken);
        if (payload.IsFailure)
        {
            return payload.Error;
        }

        DateTime now = clock.UtcNow;
        Command command = commandQueue.Enqueue(officeId, commandType, payload.Value, user.UserName, reason);

        AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(officeId, cancellationToken);
        status.PendingCommandId = command.CommandId;
        status.PendingCommandType = commandType;
        status.UpdatedAt = now;

        db.AddSyncLog(now, SyncLogLevels.Info, SyncLogEvents.CommandSent, officeId, commandType, request.RequestId, commandId: command.CommandId);
        db.AddAudit(now, user.UserName, auditAction, AuditTargetTypes.Command, command.CommandId.ToString(), officeId,
            null, new { type = commandType, payload = payload.Value }, reason, CommandStatuses.Pending, request);

        await db.SaveChangesAsync(cancellationToken);

        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.CommandStatusChanged, officeId, agent.Value.HeadOfficeId,
                new { command.CommandId, command.Type, command.Status }, clock.Now),
            cancellationToken);

        return command;
    }
}
