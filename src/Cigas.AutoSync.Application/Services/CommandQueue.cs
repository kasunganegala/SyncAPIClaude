using System.Text.Json;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Cigas.AutoSync.Application.Logging;

namespace Cigas.AutoSync.Application.Services;

/// <summary>
/// Command queue and dispatcher (SAD 6.9.1, 6.9.4): saves commands as PENDING, sends them
/// through the gateway node that holds the agent's connection, and keeps undelivered items PENDING.
/// </summary>
public interface ICommandQueue
{
    /// <summary>Adds a PENDING command to the unit of work (the caller saves).</summary>
    Command Enqueue(string officeId, string type, JsonElement? payload, string requestedBy, string? reason, Guid? broadcastId = null);

    /// <summary>Tries to deliver a saved command now. Returns the agent's reply when it answered in time.</summary>
    Task<Result<AgentReply>> DispatchAsync(Guid commandId, TimeSpan timeout, CancellationToken cancellationToken);

    /// <summary>Sends every PENDING command whose agent is connected. Returns how many were attempted.</summary>
    Task<int> DispatchPendingAsync(CancellationToken cancellationToken);

    /// <summary>Marks overdue commands EXPIRED. Returns how many expired.</summary>
    Task<int> ExpireOverdueAsync(CancellationToken cancellationToken);

    /// <summary>PENDING/SENT, unexpired commands of an office, for HELLO and the pull fallback.</summary>
    Task<IReadOnlyList<CommandMessage>> TakeOutstandingAsync(string officeId, int max, CancellationToken cancellationToken);

    CommandMessage ToMessage(Command command);
}

internal sealed class CommandQueue(
    IStagingDbContext db,
    IAgentGatewayClient gatewayClient,
    ISriLankaClock clock,
    IDashboardNotifier notifier,
    IOptions<SyncApiConfigurations> options,
    ILogger<CommandQueue> logger) : ICommandQueue
{
    private readonly ConfigManagerSettings _settings = options.Value.ConfigManager;

    public Command Enqueue(string officeId, string type, JsonElement? payload, string requestedBy, string? reason, Guid? broadcastId = null)
    {
        DateTime now = clock.UtcNow;
        int expiryHours = _settings.CommandExpiryHours.TryGetValue(type, out int hours) ? hours : _settings.DefaultCommandExpiryHours;

        var command = new Command
        {
            CommandId = Guid.CreateVersion7(),
            OfficeId = officeId,
            Type = type,
            PayloadJson = payload?.GetRawText(),
            Status = CommandStatuses.Pending,
            Attempts = 0,
            BroadcastId = broadcastId,
            Reason = reason,
            RequestedBy = requestedBy,
            RequestedAt = now,
            ExpiresAt = now.AddHours(expiryHours)
        };

        db.Commands.Add(command);
        ApplicationLog.CommandQueued(logger, command.CommandId, type, officeId, requestedBy);
        return command;
    }

    public async Task<Result<AgentReply>> DispatchAsync(Guid commandId, TimeSpan timeout, CancellationToken cancellationToken)
    {
        Command? command = await db.Commands.AsNoTracking().FirstOrDefaultAsync(c => c.CommandId == commandId, cancellationToken);
        if (command is null)
        {
            return CommandErrors.NotFound(commandId);
        }

        AgentConnection? connection = await db.AgentConnections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.OfficeId == command.OfficeId, cancellationToken);
        if (connection is null)
        {
            ApplicationLog.CommandNotDelivered(logger, commandId, command.OfficeId, ErrorCodes.Agent.NotConnected);
            return AgentErrors.NotConnected(command.OfficeId);
        }

        return await SendAsync(command, connection.GatewayNode, timeout, cancellationToken);
    }

    public async Task<int> DispatchPendingAsync(CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        var work = await (
                from c in db.Commands.AsNoTracking()
                join conn in db.AgentConnections.AsNoTracking() on c.OfficeId equals conn.OfficeId
                where c.Status == CommandStatuses.Pending && c.ExpiresAt > now
                orderby c.RequestedAt
                select new { Command = c, conn.GatewayNode })
            .Take(_settings.DispatchBatchSize)
            .ToListAsync(cancellationToken);

        if (work.Count == 0)
        {
            return 0;
        }

        TimeSpan timeout = TimeSpan.FromSeconds(_settings.CommandReplyTimeoutSeconds);
        Guid[] ids = work.Select(w => w.Command.CommandId).ToArray();

        // Mark the whole batch SENT in one statement; the gateway records ACK/NACK when the agent answers.
        await db.Commands
            .Where(c => ids.Contains(c.CommandId) && c.Status == CommandStatuses.Pending)
            .ExecuteUpdateAsync(
                s => s.SetProperty(c => c.Status, CommandStatuses.Sent)
                    .SetProperty(c => c.SentAt, now)
                    .SetProperty(c => c.Attempts, c => c.Attempts + 1),
                cancellationToken);

        // Send in parallel batches (SAD 6.9.1). Only the HTTP client runs in parallel, never the DbContext.
        var failed = new System.Collections.Concurrent.ConcurrentBag<Guid>();
        await Parallel.ForEachAsync(
            work,
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, _settings.BroadcastBatchSize), CancellationToken = cancellationToken },
            async (item, ct) =>
            {
                Result<AgentReply> reply = await gatewayClient.SendAsync(
                    item.GatewayNode, item.Command.OfficeId, ToMessage(item.Command), timeout, ct);
                if (reply.IsFailure)
                {
                    failed.Add(item.Command.CommandId);
                    ApplicationLog.CommandNotDelivered(logger, item.Command.CommandId, item.Command.OfficeId, reply.Error.Code);
                }
            });

        if (!failed.IsEmpty)
        {
            Guid[] failedIds = failed.ToArray();
            await db.Commands
                .Where(c => failedIds.Contains(c.CommandId) && c.Status == CommandStatuses.Sent)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, CommandStatuses.Pending), cancellationToken);
        }

        return work.Count;
    }

    public async Task<int> ExpireOverdueAsync(CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        int count = await db.Commands
            .Where(c => (c.Status == CommandStatuses.Pending || c.Status == CommandStatuses.Sent) && c.ExpiresAt <= now)
            .ExecuteUpdateAsync(
                s => s.SetProperty(c => c.Status, CommandStatuses.Expired)
                    .SetProperty(c => c.CompletedAt, now)
                    .SetProperty(c => c.Result, ErrorMessages.Command.Expired),
                cancellationToken);

        if (count > 0)
        {
            ApplicationLog.CommandsExpired(logger, count);
            await notifier.PublishAsync(
                new DashboardEvent(DashboardEventTypes.CommandStatusChanged, null, null, new { expired = count }, clock.Now),
                cancellationToken);
        }

        return count;
    }

    public async Task<IReadOnlyList<CommandMessage>> TakeOutstandingAsync(string officeId, int max, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        List<Command> commands = await db.Commands
            .Where(c => c.OfficeId == officeId
                        && (c.Status == CommandStatuses.Pending || c.Status == CommandStatuses.Sent)
                        && c.ExpiresAt > now)
            .OrderBy(c => c.RequestedAt)
            .Take(max)
            .ToListAsync(cancellationToken);

        foreach (Command command in commands.Where(c => c.Status == CommandStatuses.Pending))
        {
            command.Status = CommandStatuses.Sent;
            command.SentAt = now;
            command.Attempts++;
        }

        await db.SaveChangesAsync(cancellationToken);
        return commands.Select(ToMessage).ToList();
    }

    public CommandMessage ToMessage(Command command) => new()
    {
        CommandId = command.CommandId,
        Type = command.Type,
        OfficeId = command.OfficeId,
        IssuedAt = clock.ToLocal(command.RequestedAt),
        ExpiresAt = clock.ToLocal(command.ExpiresAt),
        Payload = command.PayloadJson is null ? null : JsonSerializer.Deserialize<JsonElement>(command.PayloadJson, JsonDefaults.Options)
    };

    private async Task<Result<AgentReply>> SendAsync(Command command, string gatewayNode, TimeSpan timeout, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        await db.Commands
            .Where(c => c.CommandId == command.CommandId && c.Status == CommandStatuses.Pending)
            .ExecuteUpdateAsync(
                s => s.SetProperty(c => c.Status, CommandStatuses.Sent)
                    .SetProperty(c => c.SentAt, now)
                    .SetProperty(c => c.Attempts, c => c.Attempts + 1),
                cancellationToken);

        Result<AgentReply> reply = await gatewayClient.SendAsync(gatewayNode, command.OfficeId, ToMessage(command), timeout, cancellationToken);

        if (reply.IsFailure)
        {
            // Not delivered or no answer in time: back to PENDING (unless the reply was recorded meanwhile).
            await db.Commands
                .Where(c => c.CommandId == command.CommandId && c.Status == CommandStatuses.Sent)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, CommandStatuses.Pending), cancellationToken);
            ApplicationLog.CommandNotDelivered(logger, command.CommandId, command.OfficeId, reply.Error.Code);
        }

        return reply;
    }
}
