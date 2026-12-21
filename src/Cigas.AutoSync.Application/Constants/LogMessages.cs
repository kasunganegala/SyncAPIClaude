namespace Cigas.AutoSync.Application.Constants;

/// <summary>Structured log message templates used by the Application layer.</summary>
public static class LogMessages
{
    public const string HandlingRequest = "Handling {RequestName}";
    public const string HandledRequest = "Handled {RequestName} in {ElapsedMilliseconds} ms";
    public const string RequestFailed = "{RequestName} failed with {ErrorCode}: {ErrorDescription}";

    public const string BatchAccepted = "Batch {BatchId} from office {OfficeId} accepted with {RowCount} rows";
    public const string BatchDuplicate = "Batch {BatchId} from office {OfficeId} is a duplicate; returning the original receipt";
    public const string BatchConflict = "Batch {BatchId} from office {OfficeId} conflicts: {Reason}";
    public const string BatchRejected = "Batch {BatchId} from office {OfficeId} rejected: {Reason}";
    public const string HeartbeatRecorded = "Heartbeat from office {OfficeId}: pending {PendingCount}, tally {TallyStatus}";

    public const string AgentEnrolled = "Office {OfficeId} enrolled; certificate {Thumbprint} expires {ExpiresAt}";
    public const string EnrolmentFailed = "Enrolment for office {OfficeId} failed: {Reason}";

    public const string CommandQueued = "Command {CommandId} ({CommandType}) queued for office {OfficeId} by {UserName}";
    public const string CommandDelivered = "Command {CommandId} for office {OfficeId} finished as {Status}";
    public const string CommandNotDelivered = "Command {CommandId} for office {OfficeId} stays pending: {Reason}";
    public const string CommandsExpired = "{Count} commands expired";
    public const string BroadcastQueued = "Broadcast {BroadcastId} ({CommandType}) queued for {Count} offices by {UserName}";

    public const string GlobalConfigChanged = "Global configuration version {Version} saved by {UserName}";
    public const string OfficeOverrideChanged = "Override for office {OfficeId} saved as version {Version} by {UserName}";
    public const string OfficeOverrideCleared = "Override for office {OfficeId} cleared by {UserName}";

    public const string LoginSucceeded = "User {UserName} signed in with role {Role}";
    public const string LoginFailed = "Sign-in failed for {UserName}: {Reason}";
    public const string BulkActionCompleted = "Bulk action {Action} by {UserName}: {Accepted} accepted, {Skipped} skipped";

    public const string AgentConnected = "Office {OfficeId} connected to gateway node {GatewayNode}";
    public const string AgentDisconnected = "Office {OfficeId} disconnected from gateway node {GatewayNode}: {Reason}";
    public const string PendingCommandsDelivered = "Delivering {Count} pending commands to office {OfficeId}";

    public const string StatusRulesApplied = "Time-based status rules updated {Count} offices";
    public const string LastSeenFlushed = "Wrote last-seen time for {Count} connections";
    public const string DashboardNotifyFailed = "Could not publish dashboard event {EventType}";
}
