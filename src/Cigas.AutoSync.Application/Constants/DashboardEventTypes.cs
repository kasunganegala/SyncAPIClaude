namespace Cigas.AutoSync.Application.Constants;

/// <summary>Live events pushed to dashboard clients over SignalR.</summary>
public static class DashboardEventTypes
{
    public const string BatchReceived = "BatchReceived";
    public const string HeartbeatReceived = "HeartbeatReceived";
    public const string AgentStatusChanged = "AgentStatusChanged";
    public const string CommandStatusChanged = "CommandStatusChanged";
    public const string ConfigurationChanged = "ConfigurationChanged";
    public const string SummaryChanged = "SummaryChanged";
}
