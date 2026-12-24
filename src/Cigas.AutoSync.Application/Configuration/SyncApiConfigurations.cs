namespace Cigas.AutoSync.Application.Configuration;

/// <summary>
/// System configuration bound from the "SyncApiConfigurations" section of appsettings.json.
/// </summary>
public sealed class SyncApiConfigurations
{
    public const string SectionName = "SyncApiConfigurations";

    public TimeZoneSettings TimeZone { get; init; } = new();

    public SyncApiSettings SyncApi { get; init; } = new();

    public AgentAuthenticationSettings AgentAuthentication { get; init; } = new();

    public EnrolmentSettings Enrolment { get; init; } = new();

    public ConfigManagerSettings ConfigManager { get; init; } = new();

    public AgentGatewaySettings AgentGateway { get; init; } = new();

    public DashboardSettings Dashboard { get; init; } = new();
}

public sealed class TimeZoneSettings
{
    /// <summary>IANA id of the Sri Jayawardenepura / Sri Lanka time zone.</summary>
    public string Id { get; init; } = "Asia/Colombo";

    /// <summary>Windows id used when IANA ids are not available.</summary>
    public string WindowsId { get; init; } = "Sri Lanka Standard Time";
}

public sealed class SyncApiSettings
{
    /// <summary>Maximum compressed request body (10 MB).</summary>
    public long MaxPayloadBytes { get; init; } = 10 * 1024 * 1024;

    /// <summary>Maximum size after decompression, to stop gzip bombs.</summary>
    public long MaxDecompressedBytes { get; init; } = 100 * 1024 * 1024;

    /// <summary>
    /// Null when not configured; read <see cref="AcceptedSchemaVersions"/>. No default here, because the configuration
    /// binder adds to a default list instead of replacing it.
    /// </summary>
    public IReadOnlyList<string>? SupportedSchemaVersions { get; init; }

    /// <summary>Batch schema versions the Sync API accepts.</summary>
    public IReadOnlyList<string> AcceptedSchemaVersions => SupportedSchemaVersions ?? ["1.0"];

    /// <summary>Requests allowed per office in each rate-limit window.</summary>
    public int RateLimitPermitLimit { get; init; } = 30;

    public int RateLimitWindowSeconds { get; init; } = 60;

    public int RequestTimeoutSeconds { get; init; } = 60;

    /// <summary>How many recent batch statuses a heartbeat response returns.</summary>
    public int HeartbeatBatchStatusCount { get; init; } = 10;

    /// <summary>How many pending commands a heartbeat or config response returns (pull fallback).</summary>
    public int PendingCommandsInResponse { get; init; } = 20;
}

public sealed class AgentAuthenticationSettings
{
    /// <summary>Header that carries the client certificate when TLS ends at IIS/ARR or the load balancer.</summary>
    public string CertificateForwardingHeader { get; init; } = "X-ARR-ClientCert";

    /// <summary>
    /// Trust the certificate in that header. Off unless it is turned on: the header proves nothing by itself, so it is
    /// safe only behind a proxy that sets it and removes any copy sent by the caller.
    /// </summary>
    public bool AllowForwardedCertificate { get; init; }

    /// <summary>Validate the certificate chain against the CIGAS CA (turn off only in development).</summary>
    public bool ValidateCertificateChain { get; init; } = true;
}

public sealed class EnrolmentSettings
{
    /// <summary>PFX file of the CIGAS agent CA used to sign agent certificates.</summary>
    public string? CaCertificatePath { get; init; }

    public string? CaCertificatePassword { get; init; }

    /// <summary>In development only: create an in-memory CA when no CA file is configured.</summary>
    public bool AllowDevelopmentCa { get; init; }

    /// <summary>Where the development CA is saved so that certificates stay valid after a restart.</summary>
    public string DevelopmentCaPath { get; init; } = ".devcerts/cigas-dev-agent-ca.pfx";

    public int CertificateValidityDays { get; init; } = 730;

    public string CertificateSubjectPrefix { get; init; } = "CN=";

    public string CertificateOrganization { get; init; } = "O=CIGAS Sync Agent";
}

public sealed class ConfigManagerSettings
{
    public int DefaultCommandExpiryHours { get; init; } = 24;

    /// <summary>Expiry per command type, in hours (for example SYNC_NOW: 24).</summary>
    public Dictionary<string, int> CommandExpiryHours { get; init; } = new(StringComparer.Ordinal);

    public int BroadcastBatchSize { get; init; } = 500;

    public int DispatchIntervalSeconds { get; init; } = 5;

    public int DispatchBatchSize { get; init; } = 500;

    public int PingTimeoutSeconds { get; init; } = 10;

    public int CommandReplyTimeoutSeconds { get; init; } = 15;

    /// <summary>Maximum PENDING commands per office before new ones are refused.</summary>
    public int MaxPendingCommandsPerOffice { get; init; } = 50;
}

public sealed class AgentGatewaySettings
{
    /// <summary>Name of this gateway node (written to cfg.agent_connection.gateway_node).</summary>
    public string NodeName { get; init; } = "gateway-1";

    /// <summary>Internal base URL of every gateway node, by node name.</summary>
    public Dictionary<string, string> Nodes { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Port that agents connect to (443 in production).</summary>
    public int AgentPort { get; init; } = 443;

    /// <summary>Port of the internal HTTP endpoint used by the Configuration Manager.</summary>
    public int InternalPort { get; init; } = 7300;

    public string? ServerCertificatePath { get; init; }

    public string? ServerCertificatePassword { get; init; }

    /// <summary>Gateway closes a connection with no traffic for this long (90 s).</summary>
    public int SilenceTimeoutSeconds { get; init; } = 90;

    /// <summary>How often the gateway checks for silent connections (15 s).</summary>
    public int SilenceCheckSeconds { get; init; } = 15;

    /// <summary>Time allowed between the TLS handshake and HELLO.</summary>
    public int HelloTimeoutSeconds { get; init; } = 10;

    /// <summary>Largest message body (64 KB).</summary>
    public int MaxMessageBytes { get; init; } = 64 * 1024;

    /// <summary>How often last-seen times are written to the database (once a minute).</summary>
    public int LastSeenFlushSeconds { get; init; } = 60;

    /// <summary>Thumbprints of service certificates allowed to call the internal endpoint.</summary>
    public IReadOnlyList<string> AllowedServiceThumbprints { get; init; } = [];

    /// <summary>Require a service certificate on the internal endpoint. When false, the API key is used.</summary>
    public bool RequireServiceCertificate { get; init; } = true;

    /// <summary>Shared key for the internal endpoint when service certificates are not required (development).</summary>
    public string? InternalApiKey { get; init; }

    /// <summary>Service certificate the Configuration Manager presents to the gateway.</summary>
    public string? ServiceCertificatePath { get; init; }

    public string? ServiceCertificatePassword { get; init; }
}

public sealed class DashboardSettings
{
    public int SessionMinutes { get; init; } = 30;

    public string CookieName { get; init; } = "cigas.dashboard";

    public int MaxFailedLogins { get; init; } = 5;

    public int LockoutMinutes { get; init; } = 15;

    public int DefaultPageSize { get; init; } = 50;

    public int MaxPageSize { get; init; } = 200;

    public int BulkActionLimit { get; init; } = 200;

    /// <summary>How often the time-based status rules run (one minute).</summary>
    public int StatusRulesIntervalSeconds { get; init; } = 60;

    /// <summary>Command connection counts as open when a keepalive arrived within this time (90 s).</summary>
    public int OnlineKeepaliveSeconds { get; init; } = 90;

    /// <summary>PullOnly agents count as online when contacted within this time (70 min).</summary>
    public int PullOnlyOnlineMinutes { get; init; } = 70;

    /// <summary>Lost connection becomes Network error when not re-established in this time (2 min).</summary>
    public int NetworkErrorGraceMinutes { get; init; } = 2;

    /// <summary>No contact for this many days makes the agent Unknown (3 days).</summary>
    public int UnknownAfterDays { get; init; } = 3;

    /// <summary>A sync slot passed more than this long ago without a sync is Delayed (1 hour).</summary>
    public int DelayedAfterMinutes { get; init; } = 60;

    /// <summary>Working-day time by which an agent should have connected (10:00).</summary>
    public string NotStartedFlagTime { get; init; } = "10:00";

    /// <summary>Start of working hours, used for the Network error rule.</summary>
    public string WorkingDayStartTime { get; init; } = "08:00";

    /// <summary>End of working hours (the daily cut-off), used for the Network error rule.</summary>
    public string WorkingDayEndTime { get; init; } = "22:00";

    /// <summary>Month-end view opens at this time on the last day of the month (18:00).</summary>
    public string MonthEndViewFromTime { get; init; } = "18:00";

    /// <summary>
    /// Null when not configured; read <see cref="EffectiveWorkingDays"/>. No default here, because the configuration
    /// binder adds to a default list instead of replacing it.
    /// </summary>
    public IReadOnlyList<DayOfWeek>? WorkingDays { get; init; }

    /// <summary>Working days used by the status rules (Monday to Friday unless configured).</summary>
    public IReadOnlyList<DayOfWeek> EffectiveWorkingDays => WorkingDays ??
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    /// <summary>First month of the financial year (Sri Lanka government: January).</summary>
    public int FinancialYearStartMonth { get; init; } = 1;

    public int SparklineDays { get; init; } = 14;

    public int DefaultTopCount { get; init; } = 5;

    public int MaxTopCount { get; init; } = 50;

    /// <summary>PostgreSQL NOTIFY channel used to relay live events to SignalR.</summary>
    public string NotificationChannel { get; init; } = "dashboard_events";
}
