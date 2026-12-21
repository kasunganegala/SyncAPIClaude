namespace Cigas.AutoSync.Application.Abstractions.Services;

/// <summary>
/// Receives dashboard events relayed from PostgreSQL LISTEN and delivers them to connected clients
/// (implemented by the Web API with SignalR).
/// </summary>
public interface IDashboardEventSink
{
    Task DeliverAsync(DashboardEvent dashboardEvent, CancellationToken cancellationToken);
}
