namespace Cigas.AutoSync.Infrastructure.Constants;

public static class ConnectionStringNames
{
    public const string StagingDb = "StagingDb";
}

public static class HealthCheckNames
{
    public const string StagingDb = "staging-db";
    public const string StagingDbContext = "staging-db-context";
    public const string AgentGateway = "agent-gateway";
    public const string BackgroundJobs = "background-jobs";
}

public static class HealthCheckTags
{
    public const string Live = "live";
    public const string Ready = "ready";
}

public static class HttpClientNames
{
    public const string AgentGateway = "agent-gateway";
}

public static class GatewayHttp
{
    /// <summary>Header with the shared key for the internal gateway endpoint (development only).</summary>
    public const string ApiKeyHeader = "X-Gateway-Key";

    /// <summary>Internal endpoint: {0} is the office ID.</summary>
    public const string DeliverMessagePath = "internal/agents/{0}/messages";

    public const string LiveHealthPath = "health/live";
}

public static class BackgroundJobNames
{
    public const string CommandDispatcher = "command-dispatcher";
    public const string StatusRules = "status-rules";
    public const string DashboardEventListener = "dashboard-event-listener";
}

/// <summary>Keys for pg_try_advisory_lock so that only one Web API instance runs each job at a time.</summary>
public static class AdvisoryLockKeys
{
    public const long CommandDispatcher = 7_310_001;
    public const long StatusRules = 7_310_002;
}

public static class SqlStatements
{
    public const string NextConfigVersion = "SELECT nextval('cfg.config_version_seq')::int AS \"Value\"";
    public const string Notify = "SELECT pg_notify(@channel, @payload)";
    public const string TryAdvisoryLock = "SELECT pg_try_advisory_lock(@key)";
    public const string AdvisoryUnlock = "SELECT pg_advisory_unlock(@key)";
    public const string Listen = "LISTEN \"{0}\"";
    public const string UniqueViolation = "23505";
}

public static class SqlParameters
{
    public const string Channel = "channel";
    public const string Payload = "payload";
    public const string Key = "key";
}

public static class CertificateConstants
{
    public const string DevelopmentCaSubject = "CN=CIGAS Development Agent CA";
    public const string ClientAuthenticationOid = "1.3.6.1.5.5.7.3.2";
    public const string ClientAuthenticationName = "Client Authentication";
    public const string PemCertificateLabel = "CERTIFICATE";
    public const int RsaKeySize = 2048;
    public const int DevelopmentCaValidityYears = 5;
    public const int PasswordBytes = 24;
    public const int SerialNumberBytes = 16;
}

public static class SystemContextValues
{
    public const string SystemUser = "system";
    public const string SystemRole = "SYSTEM";
}

public static class HealthCheckMessages
{
    public const string NotRunYet = "not run yet";
    public const string JobsHealthy = "Background jobs are running.";
    public const string JobsStale = "Background jobs not running: {0}.";
    public const string NoGatewayNodes = "No Agent Gateway nodes are configured.";
    public const string Unreachable = "unreachable";
    public const string GatewayHealthy = "All Agent Gateway nodes are reachable.";
    public const string GatewayDegraded = "One or more Agent Gateway nodes are not reachable; commands stay pending until agents reconnect.";
}
