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

public static class EndpointSummaries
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

public static class CsvHeaders
{
    public const string AgentList = "OfficeId,OfficeName,Location,OfficeType,HeadOfficeId,AgentStatus,LastSyncAt,LastSyncStatus,Flags,AgentVersion";
}
