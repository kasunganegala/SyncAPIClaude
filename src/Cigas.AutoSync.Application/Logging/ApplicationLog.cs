namespace Cigas.AutoSync.Application.Logging;

/// <summary>Source-generated, allocation-free log methods for the Application layer.</summary>
internal static partial class ApplicationLog
{
    [LoggerMessage(EventId = 1000, Level = LogLevel.Debug, Message = LogMessages.HandlingRequest)]
    public static partial void HandlingRequest(ILogger logger, string requestName);

    [LoggerMessage(EventId = 1001, Level = LogLevel.Debug, Message = LogMessages.HandledRequest)]
    public static partial void HandledRequest(ILogger logger, string requestName, long elapsedMilliseconds);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Warning, Message = LogMessages.RequestFailed)]
    public static partial void RequestFailed(ILogger logger, string requestName, string errorCode, string errorDescription);

    [LoggerMessage(EventId = 1100, Level = LogLevel.Information, Message = LogMessages.BatchAccepted)]
    public static partial void BatchAccepted(ILogger logger, string batchId, string officeId, int rowCount);

    [LoggerMessage(EventId = 1101, Level = LogLevel.Information, Message = LogMessages.BatchDuplicate)]
    public static partial void BatchDuplicate(ILogger logger, string batchId, string officeId);

    [LoggerMessage(EventId = 1102, Level = LogLevel.Warning, Message = LogMessages.BatchConflict)]
    public static partial void BatchConflict(ILogger logger, string batchId, string officeId, string reason);

    [LoggerMessage(EventId = 1103, Level = LogLevel.Warning, Message = LogMessages.BatchRejected)]
    public static partial void BatchRejected(ILogger logger, string batchId, string officeId, string reason);

    [LoggerMessage(EventId = 1104, Level = LogLevel.Debug, Message = LogMessages.HeartbeatRecorded)]
    public static partial void HeartbeatRecorded(ILogger logger, string officeId, int pendingCount, string? tallyStatus);

    [LoggerMessage(EventId = 1200, Level = LogLevel.Information, Message = LogMessages.AgentEnrolled)]
    public static partial void AgentEnrolled(ILogger logger, string officeId, string thumbprint, DateTime expiresAt);

    [LoggerMessage(EventId = 1201, Level = LogLevel.Warning, Message = LogMessages.EnrolmentFailed)]
    public static partial void EnrolmentFailed(ILogger logger, string officeId, string reason);

    [LoggerMessage(EventId = 1300, Level = LogLevel.Information, Message = LogMessages.CommandQueued)]
    public static partial void CommandQueued(ILogger logger, Guid commandId, string commandType, string officeId, string userName);

    [LoggerMessage(EventId = 1301, Level = LogLevel.Information, Message = LogMessages.CommandDelivered)]
    public static partial void CommandDelivered(ILogger logger, Guid commandId, string officeId, string status);

    [LoggerMessage(EventId = 1302, Level = LogLevel.Information, Message = LogMessages.CommandNotDelivered)]
    public static partial void CommandNotDelivered(ILogger logger, Guid commandId, string officeId, string reason);

    [LoggerMessage(EventId = 1303, Level = LogLevel.Information, Message = LogMessages.CommandsExpired)]
    public static partial void CommandsExpired(ILogger logger, int count);

    [LoggerMessage(EventId = 1304, Level = LogLevel.Information, Message = LogMessages.BroadcastQueued)]
    public static partial void BroadcastQueued(ILogger logger, Guid broadcastId, string commandType, int count, string userName);

    [LoggerMessage(EventId = 1400, Level = LogLevel.Information, Message = LogMessages.GlobalConfigChanged)]
    public static partial void GlobalConfigChanged(ILogger logger, int version, string userName);

    [LoggerMessage(EventId = 1401, Level = LogLevel.Information, Message = LogMessages.OfficeOverrideChanged)]
    public static partial void OfficeOverrideChanged(ILogger logger, string officeId, int version, string userName);

    [LoggerMessage(EventId = 1402, Level = LogLevel.Information, Message = LogMessages.OfficeOverrideCleared)]
    public static partial void OfficeOverrideCleared(ILogger logger, string officeId, string userName);

    [LoggerMessage(EventId = 1500, Level = LogLevel.Information, Message = LogMessages.LoginSucceeded)]
    public static partial void LoginSucceeded(ILogger logger, string userName, string role);

    [LoggerMessage(EventId = 1501, Level = LogLevel.Warning, Message = LogMessages.LoginFailed)]
    public static partial void LoginFailed(ILogger logger, string userName, string reason);

    [LoggerMessage(EventId = 1502, Level = LogLevel.Information, Message = LogMessages.BulkActionCompleted)]
    public static partial void BulkActionCompleted(ILogger logger, string action, string userName, int accepted, int skipped);

    [LoggerMessage(EventId = 1600, Level = LogLevel.Information, Message = LogMessages.AgentConnected)]
    public static partial void AgentConnected(ILogger logger, string officeId, string gatewayNode);

    [LoggerMessage(EventId = 1601, Level = LogLevel.Information, Message = LogMessages.AgentDisconnected)]
    public static partial void AgentDisconnected(ILogger logger, string officeId, string gatewayNode, string reason);

    [LoggerMessage(EventId = 1602, Level = LogLevel.Information, Message = LogMessages.PendingCommandsDelivered)]
    public static partial void PendingCommandsDelivered(ILogger logger, int count, string officeId);

    [LoggerMessage(EventId = 1700, Level = LogLevel.Debug, Message = LogMessages.StatusRulesApplied)]
    public static partial void StatusRulesApplied(ILogger logger, int count);

    [LoggerMessage(EventId = 1701, Level = LogLevel.Debug, Message = LogMessages.LastSeenFlushed)]
    public static partial void LastSeenFlushed(ILogger logger, int count);
}
