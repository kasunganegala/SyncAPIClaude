using System.Globalization;
using System.Text.Json;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Infrastructure.BackgroundJobs;
using Cigas.AutoSync.Infrastructure.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Cigas.AutoSync.Infrastructure.Notifications;

/// <summary>LISTENs on the dashboard channel and hands each event to the registered <see cref="IDashboardEventSink"/>.</summary>
internal sealed class DashboardEventListener(
    NpgsqlDataSource dataSource,
    IServiceScopeFactory scopeFactory,
    IBackgroundJobMonitor monitor,
    IOptions<SyncApiConfigurations> options,
    ILogger<DashboardEventListener> logger) : BackgroundService
{
    private const int ReconnectDelaySeconds = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string channel = options.Value.Dashboard.NotificationChannel;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(stoppingToken);
                connection.Notification += (_, e) => _ = DeliverAsync(e.Payload, stoppingToken);

                await using (NpgsqlCommand listen = connection.CreateCommand())
                {
                    listen.CommandText = string.Format(CultureInfo.InvariantCulture, SqlStatements.Listen, channel);
                    await listen.ExecuteNonQueryAsync(stoppingToken);
                }

                InfrastructureLog.ListenerConnected(logger, channel);
                while (!stoppingToken.IsCancellationRequested)
                {
                    monitor.MarkSuccess(BackgroundJobNames.DashboardEventListener);
                    await connection.WaitAsync(TimeSpan.FromSeconds(30), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                InfrastructureLog.ListenerFailed(logger, ex, ReconnectDelaySeconds);
                await Task.Delay(TimeSpan.FromSeconds(ReconnectDelaySeconds), stoppingToken);
            }
        }
    }

    private async Task DeliverAsync(string payload, CancellationToken cancellationToken)
    {
        try
        {
            DashboardEvent? dashboardEvent = JsonSerializer.Deserialize<DashboardEvent>(payload, JsonDefaults.Options);
            if (dashboardEvent is null)
            {
                return;
            }

            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            foreach (IDashboardEventSink sink in scope.ServiceProvider.GetServices<IDashboardEventSink>())
            {
                await sink.DeliverAsync(dashboardEvent, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            InfrastructureLog.ListenerBadPayload(logger, ex);
        }
    }
}
