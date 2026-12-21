using Cigas.AutoSync.AgentGateway.Connections;
using Cigas.AutoSync.Application.Features.Gateway.Connections;

namespace Cigas.AutoSync.AgentGateway.Jobs;

/// <summary>Writes the in-memory last-seen times once a minute in one batch (no database write per keepalive, SAD 6.9.7).</summary>
internal sealed partial class LastSeenFlushService(
    AgentSessionRegistry registry,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    IOptions<SyncApiConfigurations> options,
    ILogger<LastSeenFlushService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        AgentGatewaySettings settings = options.Value.AgentGateway;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.LastSeenFlushSeconds), timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                Dictionary<string, DateTime> lastSeen = registry.Snapshot().ToDictionary(s => s.OfficeId, s => s.LastSeenUtc, StringComparer.Ordinal);
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<FlushLastSeenCommand>>();
                await handler.Handle(new FlushLastSeenCommand(settings.NodeName, lastSeen), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogFlushFailed(logger, ex);
            }
        }
    }

    [LoggerMessage(EventId = 6400, Level = LogLevel.Error, Message = GatewayLogMessages.FlushFailed)]
    private static partial void LogFlushFailed(ILogger logger, Exception exception);
}
