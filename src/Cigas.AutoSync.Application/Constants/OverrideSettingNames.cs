namespace Cigas.AutoSync.Application.Constants;

/// <summary>Setting names allowed in a per-office override (camelCase, as in CONFIG_PUSH).</summary>
public static class OverrideSettingNames
{
    public const string SyncTimes = "syncTimes";
    public const string SlotWindowSeconds = "slotWindowSeconds";
    public const string CutOffTime = "cutOffTime";
    public const string MonthEndCutOffTime = "monthEndCutOffTime";
    public const string JitterSeconds = "jitterSeconds";
    public const string KeepaliveSeconds = "keepaliveSeconds";
    public const string HeartbeatMinutes = "heartbeatMinutes";
    public const string SyncApiUrl = "syncApiUrl";
    public const string MinAgentVersion = "minAgentVersion";
    public const string Transport = "transport";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        SyncTimes, SlotWindowSeconds, CutOffTime, MonthEndCutOffTime, JitterSeconds,
        KeepaliveSeconds, HeartbeatMinutes, SyncApiUrl, MinAgentVersion, Transport
    };
}

/// <summary>Sources of an effective setting, for the Reconfig action.</summary>
public static class SettingSources
{
    public const string Global = "global";
    public const string Override = "override";
}

public static class TimeFormats
{
    public const string HourMinute = "HH:mm";
}
