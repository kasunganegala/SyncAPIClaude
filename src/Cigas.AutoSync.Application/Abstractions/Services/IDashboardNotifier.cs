namespace Cigas.AutoSync.Application.Abstractions.Services;

/// <summary>
/// Publishes live dashboard events. Events go through PostgreSQL NOTIFY so that every
/// Web API instance (and the Agent Gateway) reaches every SignalR client.
/// </summary>
public interface IDashboardNotifier
{
    Task PublishAsync(DashboardEvent dashboardEvent, CancellationToken cancellationToken);
}

/// <param name="Type">One of <see cref="DashboardEventTypes"/>.</param>
/// <param name="OfficeId">Office the event is about, or null for global events.</param>
/// <param name="HeadOfficeId">Head office of the office, used to scope head office users.</param>
public sealed record DashboardEvent(string Type, string? OfficeId, string? HeadOfficeId, object? Data, DateTimeOffset At);
