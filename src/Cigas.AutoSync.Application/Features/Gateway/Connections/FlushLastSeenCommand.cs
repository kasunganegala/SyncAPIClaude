using Cigas.AutoSync.Application.Logging;

namespace Cigas.AutoSync.Application.Features.Gateway.Connections;

/// <summary>
/// Writes the in-memory last-seen times of a gateway node in one batch, once a minute
/// (no database write per keepalive, SAD 6.9.7).
/// </summary>
public sealed record FlushLastSeenCommand(string GatewayNode, IReadOnlyDictionary<string, DateTime> LastSeenUtc) : ICommand;

internal sealed class FlushLastSeenCommandHandler(IStagingDbContext db, ILogger<FlushLastSeenCommandHandler> logger)
    : ICommandHandler<FlushLastSeenCommand>
{
    /// <summary>Offices per load-and-save round, to keep the change tracker small on a busy node.</summary>
    private const int FlushChunkSize = 500;

    public async Task<Result> Handle(FlushLastSeenCommand command, CancellationToken cancellationToken)
    {
        if (command.LastSeenUtc.Count == 0)
        {
            return Result.Success();
        }

        // EF Core LINQ: load the rows of one chunk of offices, set the new times and save. EF sends one
        // UPDATE per changed row, batched into a few round trips; rows whose time did not change are skipped.
        foreach (string[] officeIds in command.LastSeenUtc.Keys.Chunk(FlushChunkSize))
        {
            List<AgentConnection> connections = await db.AgentConnections
                .Where(c => officeIds.Contains(c.OfficeId) && c.GatewayNode == command.GatewayNode)
                .ToListAsync(cancellationToken);
            foreach (AgentConnection connection in connections)
            {
                connection.LastSeenAt = command.LastSeenUtc[connection.OfficeId];
            }

            List<AgentRegistry> agents = await db.AgentRegistries
                .Where(r => officeIds.Contains(r.OfficeId))
                .ToListAsync(cancellationToken);
            foreach (AgentRegistry agent in agents)
            {
                agent.LastSeenAt = command.LastSeenUtc[agent.OfficeId];
            }

            List<AgentStatusCurrent> statuses = await db.AgentStatusCurrents
                .Where(s => officeIds.Contains(s.OfficeId))
                .ToListAsync(cancellationToken);
            foreach (AgentStatusCurrent status in statuses)
            {
                status.LastContactAt = command.LastSeenUtc[status.OfficeId];
            }

            await db.SaveChangesAsync(cancellationToken);
            db.ClearChangeTracker();
        }

        ApplicationLog.LastSeenFlushed(logger, command.LastSeenUtc.Count);
        return Result.Success();
    }
}
