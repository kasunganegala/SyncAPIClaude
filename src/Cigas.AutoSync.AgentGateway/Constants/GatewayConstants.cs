namespace Cigas.AutoSync.AgentGateway.Constants;

public static class GatewayRoutes
{
    public const string Internal = "/internal";
    public const string DeliverMessage = "/agents/{officeId}/messages";
    public const string Connections = "/connections";
    public const string HealthReady = "/health";
    public const string HealthLive = "/health/live";
}

public static class GatewayTags
{
    public const string Internal = "Agent Gateway (internal)";
}

public static class GatewayDefaults
{
    /// <summary>Size of the big-endian length prefix of each message (SAD Appendix B.4).</summary>
    public const int LengthPrefixBytes = 4;

    public const string DevelopmentServerSubject = "CN=localhost";
    public const int DevelopmentServerKeySize = 2048;
    public const int DevelopmentServerValidityDays = 365;
    public const string ServerAuthenticationOid = "1.3.6.1.5.5.7.3.1";
    public const string ServerAuthenticationName = "Server Authentication";
    public const string Localhost = "localhost";
}

public static class GatewayLogProperties
{
    public const string OfficeId = "OfficeId";
    public const string GatewayNode = "GatewayNode";
}

public static class GatewayLogMessages
{
    public const string ConnectionRejected = "Connection from {RemoteIp} rejected: {Reason}";
    public const string AgentRegistered = "Office {OfficeId} registered on node {GatewayNode} from {RemoteIp}";
    public const string AgentReplaced = "Office {OfficeId}: a new connection replaced the previous one";
    public const string ConnectionClosed = "Office {OfficeId} connection closed: {Reason}";
    public const string SilentConnectionClosed = "Office {OfficeId} silent for {Seconds} s; closing";
    public const string ProtocolError = "Office {OfficeId} protocol error: {Reason}";
    public const string UnknownMessage = "Office {OfficeId} sent unsupported message type {Type}";
    public const string ReplyNotRecorded = "Reply {CommandId} from office {OfficeId} was not recorded: {Reason}";
    public const string NodeReset = "Gateway node {GatewayNode} started; removed {Count} stale connection rows";
    public const string DevelopmentServerCertificate = "No server certificate configured: using a self-signed development certificate. Do not use in production";
    public const string ConnectionHandlerFailed = "Connection handler failed for office {OfficeId}";
    public const string FlushFailed = "Writing last-seen times failed";
    public const string Listening = "Agent Gateway {GatewayNode} listening for agents on port {AgentPort} and internal calls on port {InternalPort}";
}

public static class GatewayErrorMessages
{
    public const string MissingCertificate = "no client certificate";
    public const string HelloTimeout = "no HELLO in time";
    public const string ServiceCertificateRequired = "A registered service certificate is required.";
    public const string ApiKeyInvalid = "The gateway key is missing or wrong.";
    public const string ServiceCertificateCode = "Gateway.ServiceCertificateRequired";
    public const string ApiKeyCode = "Gateway.ApiKeyInvalid";
    public const string MissingServerCertificate = "AgentGateway:ServerCertificatePath must be set outside development.";
}

public static class ServiceSettingsNames
{
    public const string ServiceName = "CIGAS Agent Gateway";
}
