using System.Text.Json;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Infrastructure.Logging;
using Npgsql;

namespace Cigas.AutoSync.Infrastructure.Notifications;

/// <summary>
/// Publishes dashboard events with PostgreSQL NOTIFY, so events raised by any Web API instance or by
/// the Agent Gateway reach every SignalR client. Publishing never fails the caller's request.
/// </summary>
internal sealed class PostgresDashboardNotifier(
    NpgsqlDataSource dataSource,
    IOptions<SyncApiConfigurations> options,
    ILogger<PostgresDashboardNotifier> logger) : IDashboardNotifier
{
    public async Task PublishAsync(DashboardEvent dashboardEvent, CancellationToken cancellationToken)
    {
        try
        {
            await using NpgsqlCommand command = dataSource.CreateCommand(SqlStatements.Notify);
            command.Parameters.AddWithValue(SqlParameters.Channel, options.Value.Dashboard.NotificationChannel);
            command.Parameters.AddWithValue(SqlParameters.Payload, JsonSerializer.Serialize(dashboardEvent, JsonDefaults.Options));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException)
        {
            InfrastructureLog.NotifyFailed(logger, ex, dashboardEvent.Type);
        }
    }
}
