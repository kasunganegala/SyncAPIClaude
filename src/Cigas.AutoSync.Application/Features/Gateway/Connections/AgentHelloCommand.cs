using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Gateway.Connections;

/// <summary>
/// HELLO from an agent: the gateway checks that the Office ID matches the certificate, registers the
/// connection, marks the agent Online and returns the PENDING items to send (SAD 6.9.3).
/// </summary>
public sealed record AgentHelloCommand(
    string CertificateOfficeId,
    HelloMessage Hello,
    string GatewayNode,
    string? RemoteIp,
    DateTime ConnectedAtUtc) : ICommand<IReadOnlyList<CommandMessage>>;

internal sealed class AgentHelloCommandHandler(
    IStagingDbContext db,
    IAgentStatusTracker statusTracker,
    ICommandQueue commandQueue,
    IDashboardNotifier notifier,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options,
    ILogger<AgentHelloCommandHandler> logger)
    : ICommandHandler<AgentHelloCommand, IReadOnlyList<CommandMessage>>
{
    public async Task<Result<IReadOnlyList<CommandMessage>>> Handle(AgentHelloCommand command, CancellationToken cancellationToken)
    {
        if (!string.Equals(command.Hello.OfficeId, command.CertificateOfficeId, StringComparison.Ordinal))
        {
            return AgentErrors.OfficeMismatch(command.Hello.OfficeId);
        }

        AgentRegistry? agent = await db.AgentRegistries.FirstOrDefaultAsync(a => a.OfficeId == command.CertificateOfficeId, cancellationToken);
        if (agent is null)
        {
            return AgentErrors.NotFound(command.CertificateOfficeId);
        }

        if (agent.Status == AgentRegistryStatuses.Revoked)
        {
            return AgentErrors.Revoked(agent.OfficeId);
        }

        DateTime now = clock.UtcNow;

        // One live connection per office: the new connection replaces the old one.
        AgentConnection? connection = await db.AgentConnections.FirstOrDefaultAsync(c => c.OfficeId == agent.OfficeId, cancellationToken);
        if (connection is null)
        {
            connection = new AgentConnection { OfficeId = agent.OfficeId };
            db.AgentConnections.Add(connection);
        }

        connection.GatewayNode = command.GatewayNode;
        connection.RemoteIp = command.RemoteIp;
        connection.AgentVersion = command.Hello.AgentVersion;
        connection.ConfigVersion = command.Hello.ConfigVersion;
        connection.ConnectedAt = command.ConnectedAtUtc;
        connection.LastSeenAt = now;

        agent.LastConnectedAt = command.ConnectedAtUtc;
        agent.LastSeenAt = now;
        agent.LastRemoteIp = command.RemoteIp;
        agent.LastDisconnectReason = null;
        agent.AgentVersion = command.Hello.AgentVersion ?? agent.AgentVersion;
        agent.UpdatedAt = now;

        AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(agent.OfficeId, cancellationToken);
        status.AgentStatus = AgentStatuses.Online;
        status.AgentStatusAt = now;
        status.ConnectedSince = command.ConnectedAtUtc;
        status.LastContactAt = now;
        status.FlagNotStarted = false;
        status.AgentVersion = agent.AgentVersion;
        status.ConfigVersion = command.Hello.ConfigVersion ?? status.ConfigVersion;
        status.UpdatedAt = now;

        db.AddSyncLog(now, SyncLogLevels.Info, SyncLogEvents.AgentConnected, agent.OfficeId, command.GatewayNode);
        await db.SaveChangesAsync(cancellationToken);

        ApplicationLog.AgentConnected(logger, agent.OfficeId, command.GatewayNode);

        IReadOnlyList<CommandMessage> pending = await commandQueue.TakeOutstandingAsync(
            agent.OfficeId, options.Value.SyncApi.PendingCommandsInResponse, cancellationToken);
        if (pending.Count > 0)
        {
            ApplicationLog.PendingCommandsDelivered(logger, pending.Count, agent.OfficeId);
        }

        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.AgentStatusChanged, agent.OfficeId, agent.HeadOfficeId,
                new { agentStatus = AgentStatuses.Online }, clock.Now),
            cancellationToken);

        return Result.Success(pending);
    }
}
