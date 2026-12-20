namespace Cigas.AutoSync.WebApi.Constants;

/// <summary>Route templates. The URL carries the API version (SAD 6.6.3).</summary>
public static class ApiRoutes
{
    public const string Base = "/api/v1";

    public static class SyncApi
    {
        public const string Batches = "/batches";
        public const string BatchById = "/batches/{batchId}";
        public const string Heartbeat = "/heartbeat";
        public const string Config = "/config";
        public const string Enrol = "/enrol";
        public const string BatchLocation = Base + "/batches/{0}";
    }

    public static class ConfigManager
    {
        public const string GlobalConfig = "/config/global";
        public const string OfficeConfig = "/config/offices/{officeId}";
        public const string AgentCommands = "/agents/{officeId}/commands";
        public const string Broadcast = "/commands/broadcast";
        public const string CommandById = "/commands/{commandId:guid}";
        public const string Ping = "/agents/{officeId}/ping";
    }

    public static class Dashboard
    {
        public const string Group = "/dashboard";
        public const string Summary = "/summary";
        public const string Agents = "/agents";
        public const string AgentsExport = "/agents/export";
        public const string AgentDetail = "/agents/{officeId}";
        public const string ReceivedBatch = "/agents/{officeId}/received-batch";
        public const string RowStats = "/stats/rows";
        public const string TopAgents = "/stats/top";
        public const string AgentAction = "/agents/{officeId}/actions";
        public const string BulkAction = "/agents/actions/bulk";
        public const string ActionStatus = "/actions/{commandId:guid}";
        public const string AuditLog = "/audit-log";
    }

    public static class DashboardAuth
    {
        public const string Group = "/dashboard/auth";
        public const string Login = "/login";
        public const string Logout = "/logout";
        public const string Me = "/me";
    }

    public static class Hubs
    {
        public const string Dashboard = "/hubs/dashboard";
    }

    public static class Health
    {
        public const string Ready = "/health";
        public const string Live = "/health/live";
    }

    public static class Swagger
    {
        public const string DocumentName = "v1";
        public const string Endpoint = "/swagger/v1/swagger.json";
        public const string Title = "CIGAS Auto Sync API";
        public const string Description = "Sync API (SAD 6.6), Configuration Manager API (SAD 6.9) and Operations Dashboard API (SAD 6.8).";
    }
}
