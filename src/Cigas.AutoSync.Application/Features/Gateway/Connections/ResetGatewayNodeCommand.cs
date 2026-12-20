namespace Cigas.AutoSync.Application.Features.Gateway.Connections;

/// <summary>
/// Removes connection rows left by this gateway node (for example after a crash) when it starts or stops.
/// Agents reconnect after a random delay (SAD 6.9.5).
/// </summary>
public sealed record ResetGatewayNodeCommand(string GatewayNode) : ICommand<int>;

internal sealed class ResetGatewayNodeCommandHandler(IStagingDbContext db)
    : ICommandHandler<ResetGatewayNodeCommand, int>
{
    public async Task<Result<int>> Handle(ResetGatewayNodeCommand command, CancellationToken cancellationToken)
    {
        int removed = await db.AgentConnections
            .Where(c => c.GatewayNode == command.GatewayNode)
            .ExecuteDeleteAsync(cancellationToken);
        return removed;
    }
}
