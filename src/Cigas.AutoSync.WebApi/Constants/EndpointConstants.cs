namespace Cigas.AutoSync.WebApi.Constants;

public static class RequestTimeoutPolicies
{
    public const string SyncApi = "sync-api";
}

public static class EndpointNames
{
    public const string SubmitBatch = "SubmitBatch";
    public const string Heartbeat = "Heartbeat";
    public const string GetBatch = "GetBatch";
    public const string GetAgentConfig = "GetAgentConfig";
    public const string Enrol = "Enrol";

    public const string GetGlobalConfig = "GetGlobalConfig";
    public const string UpdateGlobalConfig = "UpdateGlobalConfig";
    public const string GetOfficeConfig = "GetOfficeConfig";
    public const string SetOfficeOverride = "SetOfficeOverride";
    public const string SendAgentCommand = "SendAgentCommand";
    public const string BroadcastCommand = "BroadcastCommand";
    public const string GetCommand = "GetCommand";
    public const string PingAgent = "PingAgent";

    public const string DashboardSummary = "DashboardSummary";
    public const string DashboardAgents = "DashboardAgents";
    public const string DashboardAgentsExport = "DashboardAgentsExport";
    public const string DashboardAgentDetail = "DashboardAgentDetail";
    public const string DashboardReceivedBatch = "DashboardReceivedBatch";
    public const string DashboardRowStats = "DashboardRowStats";
    public const string DashboardTopAgents = "DashboardTopAgents";
    public const string DashboardAgentAction = "DashboardAgentAction";
    public const string DashboardBulkAction = "DashboardBulkAction";
    public const string DashboardActionStatus = "DashboardActionStatus";
    public const string DashboardAuditLog = "DashboardAuditLog";

    public const string Login = "DashboardLogin";
    public const string Logout = "DashboardLogout";
    public const string Me = "DashboardMe";
}

/// <summary>Short title of each endpoint in the API reference (OpenAPI summary).</summary>
public static class EndpointSummaries
{
    public const string SubmitBatch = "Submit batch";
    public const string Heartbeat = "Send heartbeat";
    public const string GetBatch = "Get batch status";
    public const string GetAgentConfig = "Get agent configuration";
    public const string Enrol = "Enrol agent";

    public const string GetGlobalConfig = "Get global configuration";
    public const string UpdateGlobalConfig = "Update global configuration";
    public const string GetOfficeConfig = "Get office configuration";
    public const string SetOfficeOverride = "Set office configuration override";
    public const string SendAgentCommand = "Send command to agent";
    public const string BroadcastCommand = "Broadcast command";
    public const string GetCommand = "Get command status";
    public const string PingAgent = "Ping agent";

    public const string DashboardSummary = "Get dashboard summary";
    public const string DashboardAgents = "List agents";
    public const string DashboardAgentsExport = "Export agents to CSV";
    public const string DashboardAgentDetail = "Get agent details";
    public const string DashboardReceivedBatch = "Get received batch";
    public const string DashboardRowStats = "Get row statistics";
    public const string DashboardTopAgents = "Get top agents";
    public const string DashboardAgentAction = "Run agent action";
    public const string DashboardBulkAction = "Run bulk agent action";
    public const string DashboardActionStatus = "Get action status";
    public const string DashboardAuditLog = "Get audit log";

    public const string Login = "Log in";
    public const string Logout = "Log out";
    public const string Me = "Get current user";
}

/// <summary>Text under the title of each endpoint in the API reference (OpenAPI description).</summary>
public static class EndpointDescriptions
{
    public const string SubmitBatch = "Submit a batch (gzip JSON). 201 new + receipt; 200 duplicate + original receipt.";
    public const string Heartbeat = "Agent status; returns batch statuses, next sync time and pending commands.";
    public const string GetBatch = "Status of one batch of the calling office.";
    public const string GetAgentConfig = "Pull fallback: current agent settings and pending commands.";
    public const string Enrol = "One-time agent registration with an enrolment code; returns the client certificate.";

    public const string GetGlobalConfig = "Read global agent settings.";
    public const string UpdateGlobalConfig = "Change global settings and push them to all agents.";
    public const string GetOfficeConfig = "Effective settings for one office (global + override).";
    public const string SetOfficeOverride = "Set or clear a per-office override and push it to that agent.";
    public const string SendAgentCommand = "Send a command to one agent.";
    public const string BroadcastCommand = "Send a command to all agents or a head office group.";
    public const string GetCommand = "Delivery status of a command.";
    public const string PingAgent = "Ping one agent and wait up to 10 s for the reply.";

    public const string DashboardSummary = "Counts per last sync status, agent status and alert flag; KPI tiles; slot progress.";
    public const string DashboardAgents = "Paged agent list with filters; each row carries its allowed actions.";
    public const string DashboardAgentsExport = "CSV export of the filtered agent list.";
    public const string DashboardAgentDetail = "Agent detail: batches, heartbeats, receipts, tally checks, commands.";
    public const string DashboardReceivedBatch = "Data for the Check dialog.";
    public const string DashboardRowStats = "Total rows synced and the 14-day series.";
    public const string DashboardTopAgents = "Top agents by rows or failures.";
    public const string DashboardAgentAction = "Post a row action (RETRY, FORCE_SYNC, CHECK_STATUS, RECONFIG_PUSH).";
    public const string DashboardBulkAction = "Post an action for up to 200 offices; ineligible rows are skipped.";
    public const string DashboardActionStatus = "Delivery status of an action's command.";
    public const string DashboardAuditLog = "Audit log of all actions.";

    public const string Login = "Sign in with user name and password; sets the session cookie.";
    public const string Logout = "Sign out and clear the session cookie.";
    public const string Me = "The signed-in user.";
}

/// <summary>How the API reference describes the ways to authenticate.</summary>
public static class AuthenticationDescriptions
{
    public const string AgentCertificate = "**Authentication:** agent certificate.";
    public const string DashboardCookie = "**Authentication:** login cookie.";
    public const string None = "**Authentication:** none.";

    public const string AgentCertificateScheme = "Client certificate issued to the Sync Agent by the enrol endpoint, sent in the TLS handshake.";
    public const string DashboardCookieScheme = "Session cookie set by the dashboard login endpoint. The browser sends it after a successful login.";
}

public static class CsvHeaders
{
    public const string AgentList = "OfficeId,OfficeName,Location,OfficeType,HeadOfficeId,AgentStatus,LastSyncAt,LastSyncStatus,Flags,AgentVersion";
}
