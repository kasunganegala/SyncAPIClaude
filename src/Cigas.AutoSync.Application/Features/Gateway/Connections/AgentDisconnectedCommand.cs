using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Gateway.Connections;

/// <summary>
/// A command connection closed. With a BYE (clean stop) the agent is Offline at once; without one the
/// one-minute status rules decide between Network error and Offline after the grace period (SAD 6.8.2, 6.9.5).
/// </summary>
/// <param name="ConnectedAtUtc">When this connection was registered; a newer connection for the office is left alone.</param>
/// <param name="CleanStop">True when the agent sent BYE.</param>
public sealed record AgentDisconnectedCommand(
    string OfficeId,
    string GatewayNode,
    DateTime ConnectedAtUtc,
    string Reason,
    bool CleanStop,
    int? PendingBatches) : ICommand;

internal sealed class AgentDisconnectedCommandHandler(
    IStagingDbContext db,
    IAgentStatusTracker statusTracker,
    IDashboardNotifier notifier,
    ISriLankaClock clock,
    ILogger<AgentDisconnectedCommandHandler> logger)
    : ICommandHandler<AgentDisconnectedCommand>
{
    public async Task<Result> Handle(AgentDisconnectedCommand command, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;

        // Remove the connection row only if it is still this connection (not a newer one on another node).
        int removed = await db.AgentConnections
            .Where(c => c.OfficeId == command.OfficeId && c.GatewayNode == command.GatewayNode && c.ConnectedAt == command.ConnectedAtUtc)
            .ExecuteDeleteAsync(cancellationToken);

        if (removed == 0 && !command.CleanStop)
        {
            return Result.Success();
        }

        AgentRegistry? agent = await db.AgentRegistries.FirstOrDefaultAsync(a => a.OfficeId == command.OfficeId, cancellationToken);
        if (agent is null)
        {
            return Result.Failure(AgentErrors.NotFound(command.OfficeId));
        }

        agent.LastDisconnectReason = command.Reason;
        agent.LastSeenAt = now;
        agent.UpdatedAt = now;

        AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(command.OfficeId, cancellationToken);
        status.ConnectedSince = null;
        status.UpdatedAt = now;
        if (command.CleanStop)
        {
            status.AgentStatus = AgentStatuses.Offline;
            status.AgentStatusAt = now;
            status.PendingCount = command.PendingBatches ?? status.PendingCount;
            db.AddSyncLog(now, SyncLogLevels.Info, SyncLogEvents.AgentByeReceived, command.OfficeId, command.Reason);
        }
        else
        {
            // Status stays as it is until the grace period passes (status rules decide Network error or Offline).
            status.AgentStatusAt = now;
            db.AddSyncLog(now, SyncLogLevels.Warning, SyncLogEvents.AgentDisconnected, command.OfficeId, command.Reason);
        }

        await db.SaveChangesAsync(cancellationToken);
        ApplicationLog.AgentDisconnected(logger, command.OfficeId, command.GatewayNode, command.Reason);

        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.AgentStatusChanged, command.OfficeId, agent.HeadOfficeId,
                new { agentStatus = status.AgentStatus, reason = command.Reason }, clock.Now),
            cancellationToken);

        return Result.Success();
    }
}
