namespace Cigas.AutoSync.Application.Services;

/// <summary>Agent settings for one office after applying its override to the global settings.</summary>
public sealed record EffectiveConfiguration
{
    public required int ConfigVersion { get; init; }

    public required int GlobalVersion { get; init; }

    public int? OverrideVersion { get; init; }

    public required IReadOnlyList<string> SyncTimes { get; init; }

    public required int SlotWindowSeconds { get; init; }

    public required string CutOffTime { get; init; }

    public required string MonthEndCutOffTime { get; init; }

    public required int JitterSeconds { get; init; }

    public required int KeepaliveSeconds { get; init; }

    public required int HeartbeatMinutes { get; init; }

    public required string SyncApiUrl { get; init; }

    public required string MinAgentVersion { get; init; }

    public required string Transport { get; init; }

    /// <summary>Where each setting comes from: "global" or "override".</summary>
    public required IReadOnlyDictionary<string, string> Sources { get; init; }
}
