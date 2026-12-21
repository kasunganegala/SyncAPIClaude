using Cigas.AutoSync.AgentGateway.Connections;

namespace Cigas.AutoSync.AgentGateway.Jobs;

/// <summary>
/// Checks every 15 s and closes connections with no traffic for 90 s (three missed keepalives), for example
/// after a power cut, which sends no BYE (SAD 6.9.5).
/// </summary>
internal sealed partial class SilentConnectionSweeper(
    AgentSessionRegistry registry,
    TimeProvider timeProvider,
    IOptions<SyncApiConfigurations> options,
    ILogger<SilentConnectionSweeper> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        AgentGatewaySettings settings = options.Value.AgentGateway;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.SilenceCheckSeconds), timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            DateTime cutoff = timeProvider.GetUtcNow().UtcDateTime.AddSeconds(-settings.SilenceTimeoutSeconds);
            foreach (AgentSession session in registry.Snapshot().Where(s => s.LastSeenUtc < cutoff))
            {
                LogSilent(logger, session.OfficeId, settings.SilenceTimeoutSeconds);
                session.Close(DisconnectReasons.KeepaliveTimeout);
            }
        }
    }

    [LoggerMessage(EventId = 6300, Level = LogLevel.Information, Message = GatewayLogMessages.SilentConnectionClosed)]
    private static partial void LogSilent(ILogger logger, string officeId, int seconds);
}
