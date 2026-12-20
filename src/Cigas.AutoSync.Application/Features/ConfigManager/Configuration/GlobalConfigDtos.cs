namespace Cigas.AutoSync.Application.Features.ConfigManager.Configuration;

/// <summary>Global agent settings (SAD 6.9.2 PUT /config/global).</summary>
public sealed record GlobalConfigSettings
{
    /// <summary>Sync slot start times in Sri Lanka time, HH:mm (for example 10:00, 13:00, 15:00).</summary>
    public IReadOnlyList<string> SyncTimes { get; init; } = [];

    public int SlotWindowSeconds { get; init; }

    public string CutOffTime { get; init; } = string.Empty;

    public string MonthEndCutOffTime { get; init; } = string.Empty;

    public int JitterSeconds { get; init; }

    public int KeepaliveSeconds { get; init; } = 30;

    public int HeartbeatMinutes { get; init; } = 60;

    public string SyncApiUrl { get; init; } = string.Empty;

    public string MinAgentVersion { get; init; } = string.Empty;
}

public sealed record GlobalConfigResponse(int Version, GlobalConfigSettings Settings, string ChangedBy, DateTimeOffset ChangedAt, string? ChangeReason);

/// <summary>One effective setting and where it comes from.</summary>
public sealed record EffectiveSetting(object Value, string Source);

public sealed record OfficeConfigResponse(
    string OfficeId,
    int ConfigVersion,
    int GlobalVersion,
    int? OverrideVersion,
    int? AgentConfigVersion,
    IReadOnlyDictionary<string, EffectiveSetting> Settings,
    string? OverrideChangedBy,
    DateTimeOffset? OverrideChangedAt);

/// <param name="CommandId">CONFIG_PUSH command queued for the office.</param>
public sealed record ConfigChangeResult(int Version, int CommandsQueued, Guid? CommandId);
