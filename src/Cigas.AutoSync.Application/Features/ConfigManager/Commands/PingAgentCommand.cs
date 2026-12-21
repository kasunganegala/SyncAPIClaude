using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Commands;

/// <summary>
/// POST /api/v1/agents/{id}/ping: pings the agent now and waits up to 10 s for the reply
/// (dashboard Check status). The result updates the agent status (SAD 6.8.4).
/// </summary>
public sealed record PingAgentCommand(string OfficeId, string? Reason) : ICommand<PingResponse>;

internal sealed class PingAgentCommandHandler(IAgentPinger pinger) : ICommandHandler<PingAgentCommand, PingResponse>
{
    public Task<Result<PingResponse>> Handle(PingAgentCommand command, CancellationToken cancellationToken) =>
        pinger.PingAsync(command.OfficeId, command.Reason, AuditActions.CommandRequested, cancellationToken);
}

/// <summary>Sends PING and waits for the reply; shared by the Configuration Manager and the dashboard Check status action.</summary>
public interface IAgentPinger
{
    Task<Result<PingResponse>> PingAsync(string officeId, string? reason, string auditAction, CancellationToken cancellationToken);
}

internal sealed class AgentPinger(
    IStagingDbContext db,
    ICommandIssuer issuer,
    ICommandQueue commandQueue,
    IAgentStatusTracker statusTracker,
    IWorkingHours workingHours,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options) : IAgentPinger
{
    public async Task<Result<PingResponse>> PingAsync(string officeId, string? reason, string auditAction, CancellationToken cancellationToken)
    {
        Result<Command> issued = await issuer.IssueAsync(
            officeId, CommandTypes.Ping, new CommandOptions(), reason, auditAction, cancellationToken);
        if (issued.IsFailure)
        {
            return issued.Error;
        }

        int timeoutSeconds = options.Value.ConfigManager.PingTimeoutSeconds;
        Result<AgentReply> reply = await commandQueue.DispatchAsync(issued.Value.CommandId, TimeSpan.FromSeconds(timeoutSeconds), cancellationToken);

        DateTime now = clock.UtcNow;
        AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(officeId, cancellationToken);
        if (reply.IsSuccess && reply.Value.IsAck)
        {
            status.AgentStatus = AgentStatuses.Online;
        }
        else
        {
            // The latest PING failed: Network error in working hours, Offline outside them (SAD 6.8.2).
            status.AgentStatus = workingHours.IsWorkingTime(clock.Now) ? AgentStatuses.NetworkError : AgentStatuses.Offline;
        }

        status.AgentStatusAt = now;
        status.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);

        Heartbeat? heartbeat = await db.Heartbeats.AsNoTracking()
            .Where(h => h.OfficeId == officeId)
            .OrderByDescending(h => h.ReceivedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return new PingResponse(
            officeId,
            reply.IsSuccess && reply.Value.IsAck,
            status.AgentStatus,
            issued.Value.CommandId,
            reply.IsSuccess ? reply.Value.AgentVersion : status.AgentVersion,
            reply.IsSuccess ? reply.Value.LastConfirmedSequence : null,
            clock.ToLocal(status.ConnectedSince),
            heartbeat is null
                ? null
                : new LatestHeartbeat(clock.ToLocal(heartbeat.ReceivedAt), heartbeat.AgentVersion, heartbeat.PendingCount,
                    heartbeat.LastError, heartbeat.TallyStatus, clock.ToLocal(heartbeat.TallyCheckedAt)),
            reply.IsFailure ? reply.Error.Description : null);
    }
}
