namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Levels of sync.sync_log.</summary>
public static class SyncLogLevels
{
    public const string Info = "INFO";
    public const string Warning = "WARNING";
    public const string Error = "ERROR";
}

/// <summary>Events written to sync.sync_log (SAD 14.1).</summary>
public static class SyncLogEvents
{
    public const string BatchReceived = "BATCH_RECEIVED";
    public const string BatchDuplicate = "BATCH_DUPLICATE";
    public const string BatchRejected = "BATCH_REJECTED";
    public const string BatchConflict = "BATCH_CONFLICT";
    public const string HeartbeatReceived = "HEARTBEAT_RECEIVED";
    public const string AgentEnrolled = "AGENT_ENROLLED";
    public const string AgentConnected = "AGENT_CONNECTED";
    public const string AgentDisconnected = "AGENT_DISCONNECTED";
    public const string AgentByeReceived = "AGENT_BYE";
    public const string CommandSent = "COMMAND_SENT";
    public const string CommandAcked = "COMMAND_ACKED";
    public const string CommandFailed = "COMMAND_FAILED";
    public const string CommandExpired = "COMMAND_EXPIRED";
}

/// <summary>Actions written to audit.audit_log (SAD 14.1).</summary>
public static class AuditActions
{
    public const string Login = "LOGIN";
    public const string LoginFailed = "LOGIN_FAILED";
    public const string Logout = "LOGOUT";
    public const string GlobalConfigChanged = "GLOBAL_CONFIG_CHANGED";
    public const string OfficeOverrideSet = "OFFICE_OVERRIDE_SET";
    public const string OfficeOverrideCleared = "OFFICE_OVERRIDE_CLEARED";
    public const string CommandRequested = "COMMAND_REQUESTED";
    public const string BroadcastRequested = "BROADCAST_REQUESTED";
    public const string DashboardAction = "DASHBOARD_ACTION";
    public const string AgentEnrolled = "AGENT_ENROLLED";
}

/// <summary>Target types written to audit.audit_log.</summary>
public static class AuditTargetTypes
{
    public const string User = "USER";
    public const string GlobalConfig = "GLOBAL_CONFIG";
    public const string OfficeConfig = "OFFICE_CONFIG";
    public const string Command = "COMMAND";
    public const string Broadcast = "BROADCAST";
    public const string Agent = "AGENT";
}

/// <summary>Results written to audit.audit_log.</summary>
public static class AuditResults
{
    public const string Success = "SUCCESS";
    public const string Failed = "FAILED";
    public const string Skipped = "SKIPPED";
}

/// <summary>Who requested a command when it was not a dashboard user.</summary>
public static class SystemUsers
{
    public const string System = "system";
    public const string Agent = "agent";
}
