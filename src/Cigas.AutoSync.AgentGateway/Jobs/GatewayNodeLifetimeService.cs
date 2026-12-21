using Cigas.AutoSync.AgentGateway.Connections;
using Cigas.AutoSync.Application.Features.Gateway.Connections;

namespace Cigas.AutoSync.AgentGateway.Jobs;

/// <summary>
/// On start, removes connection rows this node left behind; on stop, closes every connection so agents
/// reconnect to the other node after their random delay (SAD 6.9.5).
/// </summary>
internal sealed partial class GatewayNodeLifetimeService(
    AgentSessionRegistry registry,
    IServiceScopeFactory scopeFactory,
    IOptions<SyncApiConfigurations> options,
    ILogger<GatewayNodeLifetimeService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        AgentGatewaySettings settings = options.Value.AgentGateway;
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ResetGatewayNodeCommand, int>>();
        Result<int> removed = await handler.Handle(new ResetGatewayNodeCommand(settings.NodeName), cancellationToken);
        LogNodeReset(logger, settings.NodeName, removed.IsSuccess ? removed.Value : 0);
        LogListening(logger, settings.NodeName, settings.AgentPort, settings.InternalPort);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (AgentSession session in registry.Snapshot())
        {
            session.Close(DisconnectReasons.GatewayStopping);
        }

        return Task.CompletedTask;
    }

    [LoggerMessage(EventId = 6200, Level = LogLevel.Information, Message = GatewayLogMessages.NodeReset)]
    private static partial void LogNodeReset(ILogger logger, string gatewayNode, int count);

    [LoggerMessage(EventId = 6201, Level = LogLevel.Information, Message = GatewayLogMessages.Listening)]
    private static partial void LogListening(ILogger logger, string gatewayNode, int agentPort, int internalPort);
}
