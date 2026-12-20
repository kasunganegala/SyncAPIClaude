namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Whether the agent itself can be reached (SAD 6.8.2).</summary>
public static class AgentStatuses
{
    public const string Online = "ONLINE";
    public const string Offline = "OFFLINE";
    public const string NetworkError = "NETWORK_ERROR";
    public const string Unknown = "UNKNOWN";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Online, Offline, NetworkError, Unknown
    };
}

/// <summary>Reasons an agent gives in BYE, plus reasons recorded by the gateway.</summary>
public static class DisconnectReasons
{
    public const string SignOut = "sign-out";
    public const string Shutdown = "shutdown";
    public const string Sleep = "sleep";
    public const string Exit = "exit";
    public const string ConnectionLost = "connection-lost";
    public const string KeepaliveTimeout = "keepalive-timeout";
    public const string Replaced = "replaced";
    public const string GatewayStopping = "gateway-stopping";
    public const string ProtocolError = "protocol-error";
}
