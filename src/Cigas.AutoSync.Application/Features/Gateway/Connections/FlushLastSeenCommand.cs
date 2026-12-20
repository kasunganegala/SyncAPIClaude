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
    public async Task<Result> Handle(FlushLastSeenCommand command, CancellationToken cancellationToken)
    {
        if (command.LastSeenUtc.Count == 0)
        {
            return Result.Success();
        }

        string[] officeIds = command.LastSeenUtc.Keys.ToArray();
        DateTime[] seen = officeIds.Select(id => command.LastSeenUtc[id]).ToArray();

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
             UPDATE cfg.agent_connection AS c
                SET last_seen_at = v.seen
               FROM unnest({officeIds}::text[], {seen}::timestamptz[]) AS v(office_id, seen)
              WHERE c.office_id = v.office_id AND c.gateway_node = {command.GatewayNode};

             UPDATE sync.agent_registry AS r
                SET last_seen_at = v.seen
               FROM unnest({officeIds}::text[], {seen}::timestamptz[]) AS v(office_id, seen)
              WHERE r.office_id = v.office_id;

             UPDATE dash.agent_status_current AS s
                SET last_contact_at = v.seen
               FROM unnest({officeIds}::text[], {seen}::timestamptz[]) AS v(office_id, seen)
              WHERE s.office_id = v.office_id;
             """,
            cancellationToken);

        ApplicationLog.LastSeenFlushed(logger, officeIds.Length);
        return Result.Success();
    }
}
