namespace Cigas.AutoSync.Infrastructure.Logging;

internal static partial class InfrastructureLog
{
    [LoggerMessage(EventId = 3000, Level = LogLevel.Information, Message = InfrastructureLogMessages.JobStarted)]
    public static partial void JobStarted(ILogger logger, string jobName);

    [LoggerMessage(EventId = 3001, Level = LogLevel.Error, Message = InfrastructureLogMessages.JobFailed)]
    public static partial void JobFailed(ILogger logger, Exception exception, string jobName);

    [LoggerMessage(EventId = 3002, Level = LogLevel.Debug, Message = InfrastructureLogMessages.JobSkippedLock)]
    public static partial void JobSkippedLock(ILogger logger, string jobName);

    [LoggerMessage(EventId = 3003, Level = LogLevel.Debug, Message = InfrastructureLogMessages.DispatchedCommands)]
    public static partial void DispatchedCommands(ILogger logger, int count);

    [LoggerMessage(EventId = 3100, Level = LogLevel.Warning, Message = InfrastructureLogMessages.NotifyFailed)]
    public static partial void NotifyFailed(ILogger logger, Exception exception, string eventType);

    [LoggerMessage(EventId = 3101, Level = LogLevel.Information, Message = InfrastructureLogMessages.ListenerConnected)]
    public static partial void ListenerConnected(ILogger logger, string channel);

    [LoggerMessage(EventId = 3102, Level = LogLevel.Warning, Message = InfrastructureLogMessages.ListenerFailed)]
    public static partial void ListenerFailed(ILogger logger, Exception exception, int delaySeconds);

    [LoggerMessage(EventId = 3103, Level = LogLevel.Warning, Message = InfrastructureLogMessages.ListenerBadPayload)]
    public static partial void ListenerBadPayload(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 3200, Level = LogLevel.Warning, Message = InfrastructureLogMessages.GatewayCallFailed)]
    public static partial void GatewayCallFailed(ILogger logger, Exception exception, string gatewayNode, string officeId);

    [LoggerMessage(EventId = 3201, Level = LogLevel.Warning, Message = InfrastructureLogMessages.GatewayNodeUnknown)]
    public static partial void GatewayNodeUnknown(ILogger logger, string gatewayNode);

    [LoggerMessage(EventId = 3300, Level = LogLevel.Warning, Message = InfrastructureLogMessages.DevelopmentCaCreated)]
    public static partial void DevelopmentCaCreated(ILogger logger, string path);

    [LoggerMessage(EventId = 3301, Level = LogLevel.Information, Message = InfrastructureLogMessages.CertificateIssued)]
    public static partial void CertificateIssued(ILogger logger, string thumbprint, string officeId);
}
