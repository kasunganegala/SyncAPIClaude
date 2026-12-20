using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Commands;

/// <summary>GET /api/v1/commands/{commandId} and GET /api/v1/dashboard/actions/{commandId}.</summary>
public sealed record GetCommandStatusQuery(Guid CommandId) : IQuery<CommandStatusResponse>;

internal sealed class GetCommandStatusQueryHandler(IStagingDbContext db, IOfficeScope scope, ISriLankaClock clock)
    : IQueryHandler<GetCommandStatusQuery, CommandStatusResponse>
{
    public async Task<Result<CommandStatusResponse>> Handle(GetCommandStatusQuery query, CancellationToken cancellationToken)
    {
        Command? command = await db.Commands.AsNoTracking().FirstOrDefaultAsync(c => c.CommandId == query.CommandId, cancellationToken);
        if (command is null)
        {
            return CommandErrors.NotFound(query.CommandId);
        }

        Result<AgentRegistry> inScope = await scope.EnsureAsync(command.OfficeId, cancellationToken);
        if (inScope.IsFailure)
        {
            return CommandErrors.NotFound(query.CommandId);
        }

        return ToResponse(command, clock);
    }

    internal static CommandStatusResponse ToResponse(Command c, ISriLankaClock clock) => new(
        c.CommandId, c.OfficeId, c.Type, c.Status, c.Attempts, c.RequestedBy,
        clock.ToLocal(c.RequestedAt), clock.ToLocal(c.ExpiresAt), clock.ToLocal(c.SentAt), clock.ToLocal(c.CompletedAt),
        c.Result, c.Reason, c.BroadcastId);
}
