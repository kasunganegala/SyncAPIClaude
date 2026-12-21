namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Command channel message types sent to agents (SAD 6.9.3).</summary>
public static class CommandTypes
{
    public const string ConfigPush = "CONFIG_PUSH";
    public const string SyncNow = "SYNC_NOW";
    public const string Resync = "RESYNC";
    public const string UpdateAgent = "UPDATE_AGENT";
    public const string Ping = "PING";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        ConfigPush, SyncNow, Resync, UpdateAgent, Ping
    };
}

/// <summary>Messages sent by agents to the gateway (SAD 6.9.3, Appendix B.4/B.5).</summary>
public static class AgentMessageTypes
{
    public const string Hello = "HELLO";
    public const string Keepalive = "KEEPALIVE";
    public const string Bye = "BYE";
    public const string Ack = "ACK";
    public const string Nack = "NACK";
}

/// <summary>Command queue statuses (SAD 6.9.1).</summary>
public static class CommandStatuses
{
    public const string Pending = "PENDING";
    public const string Sent = "SENT";
    public const string Acked = "ACKED";
    public const string Failed = "FAILED";
    public const string Expired = "EXPIRED";

    public static readonly IReadOnlySet<string> Final = new HashSet<string>(StringComparer.Ordinal) { Acked, Failed, Expired };
}

/// <summary>SYNC_NOW modes (SAD 6.8.4).</summary>
public static class SyncNowModes
{
    public const string Retry = "RETRY";
    public const string Force = "FORCE";
}
