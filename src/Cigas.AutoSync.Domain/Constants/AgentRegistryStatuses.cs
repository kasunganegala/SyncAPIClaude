namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Values of sync.agent_registry.status.</summary>
public static class AgentRegistryStatuses
{
    public const string Active = "ACTIVE";
    public const string Inactive = "INACTIVE";
    public const string Revoked = "REVOKED";
}

/// <summary>Office types in the agent registry (SAD 6.8.6).</summary>
public static class OfficeTypes
{
    public const string Head = "HEAD";
    public const string Mid = "MID";
    public const string Sub = "SUB";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Head, Mid, Sub };
}

/// <summary>Command channel transport per office (SAD 6.9.6).</summary>
public static class AgentTransports
{
    public const string Socket = "SOCKET";
    public const string LongPoll = "LONGPOLL";
    public const string PullOnly = "PULLONLY";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Socket, LongPoll, PullOnly };
}
