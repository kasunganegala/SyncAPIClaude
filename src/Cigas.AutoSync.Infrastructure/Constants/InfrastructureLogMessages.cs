namespace Cigas.AutoSync.Infrastructure.Constants;

/// <summary>Structured log message templates used by the Infrastructure layer.</summary>
public static class InfrastructureLogMessages
{
    public const string JobStarted = "Background job {JobName} started";
    public const string JobFailed = "Background job {JobName} failed";
    public const string JobSkippedLock = "Background job {JobName} skipped: another instance holds the lock";
    public const string DispatchedCommands = "Dispatched {Count} pending commands";
    public const string NotifyFailed = "Could not publish dashboard event {EventType}";
    public const string ListenerConnected = "Listening for dashboard events on channel {Channel}";
    public const string ListenerFailed = "Dashboard event listener failed; reconnecting in {DelaySeconds} s";
    public const string ListenerBadPayload = "Ignored a dashboard event that could not be read";
    public const string GatewayCallFailed = "Call to gateway node {GatewayNode} for office {OfficeId} failed";
    public const string GatewayNodeUnknown = "Gateway node {GatewayNode} is not configured";
    public const string DevelopmentCaCreated = "No CA certificate configured: created a development CA at {Path}. Do not use in production";
    public const string CertificateIssued = "Issued certificate {Thumbprint} for office {OfficeId}";
}
