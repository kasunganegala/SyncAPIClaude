using System.Text.Json;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Gateway.Replies;

/// <summary>Records an agent's ACK or NACK (from the command channel or the heartbeat pull fallback).</summary>
public interface IAgentReplyRecorder
{
    Task<Result> RecordAsync(string officeId, AgentReply reply, CancellationToken cancellationToken);
}

internal sealed class AgentReplyRecorder(
    IStagingDbContext db,
    IAgentStatusTracker statusTracker,
    IDashboardNotifier notifier,
    ISriLankaClock clock,
    ILogger<AgentReplyRecorder> logger) : IAgentReplyRecorder
{
    public async Task<Result> RecordAsync(string officeId, AgentReply reply, CancellationToken cancellationToken)
    {
        Command? command = await db.Commands.FirstOrDefaultAsync(
            c => c.CommandId == reply.CommandId && c.OfficeId == officeId, cancellationToken);
        if (command is null)
        {
            return Result.Failure(CommandErrors.NotFound(reply.CommandId));
        }

        if (CommandStatuses.Final.Contains(command.Status))
        {
            // Duplicate reply (agent and dispatcher both reported it): nothing to change.
            return Result.Success();
        }

        DateTime now = clock.UtcNow;
        command.Status = reply.IsAck ? CommandStatuses.Acked : CommandStatuses.Failed;
        command.CompletedAt = now;
        command.Result = reply.IsAck ? JsonSerializer.Serialize(reply, JsonDefaults.Options) : reply.Reason;

        AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(officeId, cancellationToken);
        status.LastContactAt = now;
        status.AgentVersion = reply.AgentVersion ?? status.AgentVersion;
        if (command.Type == CommandTypes.Ping && reply.IsAck)
        {
            status.AgentStatus = AgentStatuses.Online;
            status.AgentStatusAt = now;
        }

        if (command.Type == CommandTypes.ConfigPush && reply.IsAck && command.PayloadJson is not null)
        {
            using JsonDocument payload = JsonDocument.Parse(command.PayloadJson);
            if (payload.RootElement.TryGetProperty("configVersion", out JsonElement version) && version.TryGetInt32(out int v))
            {
                status.ConfigVersion = v;
            }
        }

        if (status.PendingCommandId == command.CommandId)
        {
            status.PendingCommandId = null;
            status.PendingCommandType = null;
        }

        status.UpdatedAt = now;
        db.AddSyncLog(now, reply.IsAck ? SyncLogLevels.Info : SyncLogLevels.Warning,
            reply.IsAck ? SyncLogEvents.CommandAcked : SyncLogEvents.CommandFailed,
            officeId, reply.Reason, commandId: command.CommandId);

        await db.SaveChangesAsync(cancellationToken);
        ApplicationLog.CommandDelivered(logger, command.CommandId, officeId, command.Status);

        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.CommandStatusChanged, officeId, null,
                new { command.CommandId, command.Type, command.Status }, clock.Now),
            cancellationToken);

        return Result.Success();
    }
}
