namespace Cigas.AutoSync.Infrastructure.Constants;

/// <summary>Names of the environment-specific values in the .env file (or real environment variables).</summary>
public static class EnvironmentVariableNames
{
    /// <summary>Full path of the .env file to load, when it is not found by searching up from the app folder.</summary>
    public const string EnvironmentFilePath = "CIGAS_ENV_FILE";

    public const string StagingDbHost = "STAGING_DB_HOST";
    public const string StagingDbPort = "STAGING_DB_PORT";
    public const string StagingDbName = "STAGING_DB_NAME";
    public const string StagingDbUser = "STAGING_DB_USER";
    public const string StagingDbPassword = "STAGING_DB_PASSWORD";
    public const string StagingDbOptions = "STAGING_DB_OPTIONS";

    public const string AllowedHosts = "ALLOWED_HOSTS";
    public const string LogMinimumLevel = "LOG_MINIMUM_LEVEL";
    public const string LogDirectory = "LOG_DIRECTORY";

    public const string AgentCaCertificatePath = "AGENT_CA_CERTIFICATE_PATH";
    public const string AgentCaCertificatePassword = "AGENT_CA_CERTIFICATE_PASSWORD";
    public const string AgentDevelopmentCaEnabled = "AGENT_DEVELOPMENT_CA_ENABLED";
    public const string AgentDevelopmentCaPath = "AGENT_DEVELOPMENT_CA_PATH";

    public const string AgentCertificateForwardingEnabled = "AGENT_CERTIFICATE_FORWARDING_ENABLED";
    public const string AgentCertificateForwardingHeader = "AGENT_CERTIFICATE_FORWARDING_HEADER";
    public const string AgentCertificateCheckRevocation = "AGENT_CERTIFICATE_CHECK_REVOCATION";

    public const string GatewayNodes = "AGENT_GATEWAY_NODES";
    public const string GatewayInternalApiKey = "AGENT_GATEWAY_INTERNAL_API_KEY";
    public const string GatewayRequireServiceCertificate = "AGENT_GATEWAY_REQUIRE_SERVICE_CERTIFICATE";
    public const string GatewayServiceCertificatePath = "AGENT_GATEWAY_SERVICE_CERTIFICATE_PATH";
    public const string GatewayServiceCertificatePassword = "AGENT_GATEWAY_SERVICE_CERTIFICATE_PASSWORD";
    public const string GatewayNodeName = "AGENT_GATEWAY_NODE_NAME";
    public const string GatewayAgentPort = "AGENT_GATEWAY_AGENT_PORT";
    public const string GatewayInternalPort = "AGENT_GATEWAY_INTERNAL_PORT";
    public const string GatewayServerCertificatePath = "AGENT_GATEWAY_SERVER_CERTIFICATE_PATH";
    public const string GatewayServerCertificatePassword = "AGENT_GATEWAY_SERVER_CERTIFICATE_PASSWORD";
    public const string GatewayAllowedServiceThumbprints = "AGENT_GATEWAY_ALLOWED_SERVICE_THUMBPRINTS";
}

/// <summary>Configuration keys that the .env values are written to.</summary>
public static class EnvironmentConfigurationKeys
{
    private const string Root = "SyncApiConfigurations:";

    public const string StagingDbConnectionString = "ConnectionStrings:StagingDb";
    public const string AllowedHosts = "AllowedHosts";
    public const string SerilogMinimumLevel = "Serilog:MinimumLevel:Default";
    public const string SerilogWriteTo = "Serilog:WriteTo";
    public const string SerilogSinkName = "Name";
    public const string SerilogFileSinkName = "File";
    public const string SerilogPathArgument = "Args:path";

    public const string EnrolmentCaCertificatePath = Root + "Enrolment:CaCertificatePath";
    public const string EnrolmentCaCertificatePassword = Root + "Enrolment:CaCertificatePassword";
    public const string EnrolmentAllowDevelopmentCa = Root + "Enrolment:AllowDevelopmentCa";
    public const string EnrolmentDevelopmentCaPath = Root + "Enrolment:DevelopmentCaPath";

    public const string AllowForwardedCertificate = Root + "AgentAuthentication:AllowForwardedCertificate";
    public const string CertificateForwardingHeader = Root + "AgentAuthentication:CertificateForwardingHeader";
    public const string CheckRevocation = Root + "AgentAuthentication:CheckRevocation";

    public const string GatewayNodes = Root + "AgentGateway:Nodes";
    public const string GatewayInternalApiKey = Root + "AgentGateway:InternalApiKey";
    public const string GatewayRequireServiceCertificate = Root + "AgentGateway:RequireServiceCertificate";
    public const string GatewayServiceCertificatePath = Root + "AgentGateway:ServiceCertificatePath";
    public const string GatewayServiceCertificatePassword = Root + "AgentGateway:ServiceCertificatePassword";
    public const string GatewayNodeName = Root + "AgentGateway:NodeName";
    public const string GatewayAgentPort = Root + "AgentGateway:AgentPort";
    public const string GatewayInternalPort = Root + "AgentGateway:InternalPort";
    public const string GatewayServerCertificatePath = Root + "AgentGateway:ServerCertificatePath";
    public const string GatewayServerCertificatePassword = Root + "AgentGateway:ServerCertificatePassword";
    public const string GatewayAllowedServiceThumbprints = Root + "AgentGateway:AllowedServiceThumbprints";
}

public static class EnvironmentFileSyntax
{
    public const string FileName = ".env";
    public const string Comment = "#";
    public const string InlineComment = " #";
    public const string ExportPrefix = "export ";
    public const char Assignment = '=';
    public const char ListSeparator = ',';
    public const char NodeSeparator = ';';
    public const char ConfigurationSeparator = ':';
}
