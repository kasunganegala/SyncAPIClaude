using Microsoft.AspNetCore.SignalR;

namespace Cigas.AutoSync.WebApi.Hubs;

/// <summary>Delivers events relayed from PostgreSQL LISTEN to the right SignalR groups.</summary>
internal sealed partial class SignalRDashboardEventSink(IHubContext<DashboardHub, IDashboardClient> hub, ILogger<SignalRDashboardEventSink> logger)
    : IDashboardEventSink
{
    public async Task DeliverAsync(DashboardEvent dashboardEvent, CancellationToken cancellationToken)
    {
        try
        {
            var groups = new List<string> { HubGroups.AllOffices };
            if (dashboardEvent.Type == DashboardEventTypes.SummaryChanged)
            {
                groups.Add(HubGroups.SummaryOnly);
            }

            if (!string.IsNullOrEmpty(dashboardEvent.HeadOfficeId))
            {
                groups.Add(HubGroups.HeadOfficePrefix + dashboardEvent.HeadOfficeId);
            }
            else if (dashboardEvent.OfficeId is null)
            {
                // Global events (summary refresh, configuration) go to every scope.
                groups.Add(HubGroups.ScopedOffices);
            }

            await hub.Clients.Groups(groups).DashboardEvent(dashboardEvent);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            LogFailed(logger, ex, dashboardEvent.Type);
        }
    }

    [LoggerMessage(EventId = 5200, Level = LogLevel.Warning, Message = WebApiLogMessages.DashboardEventFailed)]
    private static partial void LogFailed(ILogger logger, Exception exception, string eventType);
}
