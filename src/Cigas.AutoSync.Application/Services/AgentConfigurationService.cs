using System.Globalization;
using System.Text.Json;
using Cigas.AutoSync.Application.Common;

namespace Cigas.AutoSync.Application.Services;

/// <summary>Reads the configuration store and builds the effective settings of an office (SAD 6.9.1).</summary>
public interface IAgentConfigurationService
{
    Task<AgentConfig?> GetCurrentGlobalAsync(CancellationToken cancellationToken);

    Task<Result<EffectiveConfiguration>> GetEffectiveAsync(string officeId, CancellationToken cancellationToken);

    EffectiveConfiguration Merge(AgentConfig global, AgentConfigOverride? configOverride, string registryTransport);

    JsonElement ToConfigPushPayload(EffectiveConfiguration configuration);
}

internal sealed class AgentConfigurationService(IStagingDbContext db) : IAgentConfigurationService
{
    public Task<AgentConfig?> GetCurrentGlobalAsync(CancellationToken cancellationToken) =>
        db.AgentConfigs.AsNoTracking().OrderByDescending(c => c.Version).FirstOrDefaultAsync(cancellationToken);

    public async Task<Result<EffectiveConfiguration>> GetEffectiveAsync(string officeId, CancellationToken cancellationToken)
    {
        AgentRegistry? agent = await db.AgentRegistries.AsNoTracking()
            .FirstOrDefaultAsync(a => a.OfficeId == officeId, cancellationToken);
        if (agent is null)
        {
            return AgentErrors.NotFound(officeId);
        }

        AgentConfig? global = await GetCurrentGlobalAsync(cancellationToken);
        if (global is null)
        {
            return ConfigErrors.GlobalNotFound;
        }

        AgentConfigOverride? configOverride = await db.AgentConfigOverrides.AsNoTracking()
            .FirstOrDefaultAsync(o => o.OfficeId == officeId, cancellationToken);

        return Merge(global, configOverride, agent.Transport);
    }

    public EffectiveConfiguration Merge(AgentConfig global, AgentConfigOverride? configOverride, string registryTransport)
    {
        var sources = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in OverrideSettingNames.All)
        {
            sources[name] = SettingSources.Global;
        }

        Dictionary<string, JsonElement> values = configOverride is null
            ? []
            : JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(configOverride.SettingsJson, JsonDefaults.Options) ?? [];

        T Pick<T>(string name, T globalValue, Func<JsonElement, T> read)
        {
            if (values.TryGetValue(name, out JsonElement element) && element.ValueKind is not JsonValueKind.Null)
            {
                sources[name] = SettingSources.Override;
                return read(element);
            }

            return globalValue;
        }

        return new EffectiveConfiguration
        {
            ConfigVersion = Math.Max(global.Version, configOverride?.Version ?? 0),
            GlobalVersion = global.Version,
            OverrideVersion = configOverride?.Version,
            SyncTimes = Pick(OverrideSettingNames.SyncTimes, (IReadOnlyList<string>)global.SyncTimes,
                e => e.EnumerateArray().Select(x => x.GetString()!).ToList()),
            SlotWindowSeconds = Pick(OverrideSettingNames.SlotWindowSeconds, global.SlotWindowSeconds, e => e.GetInt32()),
            CutOffTime = Pick(OverrideSettingNames.CutOffTime, FormatTime(global.CutOffTime), e => e.GetString()!),
            MonthEndCutOffTime = Pick(OverrideSettingNames.MonthEndCutOffTime, FormatTime(global.MonthEndCutOffTime), e => e.GetString()!),
            JitterSeconds = Pick(OverrideSettingNames.JitterSeconds, global.JitterSeconds, e => e.GetInt32()),
            KeepaliveSeconds = Pick(OverrideSettingNames.KeepaliveSeconds, global.KeepaliveSeconds, e => e.GetInt32()),
            HeartbeatMinutes = Pick(OverrideSettingNames.HeartbeatMinutes, global.HeartbeatMinutes, e => e.GetInt32()),
            SyncApiUrl = Pick(OverrideSettingNames.SyncApiUrl, global.SyncApiUrl, e => e.GetString()!),
            MinAgentVersion = Pick(OverrideSettingNames.MinAgentVersion, global.MinAgentVersion, e => e.GetString()!),
            Transport = Pick(OverrideSettingNames.Transport, registryTransport, e => e.GetString()!),
            Sources = sources
        };
    }

    public JsonElement ToConfigPushPayload(EffectiveConfiguration configuration) =>
        JsonSerializer.SerializeToElement(new ConfigPushPayload(
            configuration.ConfigVersion,
            configuration.SyncTimes,
            configuration.SlotWindowSeconds,
            configuration.CutOffTime,
            configuration.MonthEndCutOffTime,
            configuration.JitterSeconds,
            configuration.KeepaliveSeconds,
            configuration.HeartbeatMinutes,
            configuration.SyncApiUrl,
            configuration.MinAgentVersion,
            configuration.Transport), JsonDefaults.Options);

    internal static string FormatTime(TimeOnly time) => time.ToString(TimeFormats.HourMinute, CultureInfo.InvariantCulture);

    /// <summary>CONFIG_PUSH payload (SAD Appendix B.4).</summary>
    private sealed record ConfigPushPayload(
        int ConfigVersion,
        IReadOnlyList<string> SyncTimes,
        int SlotWindowSeconds,
        string CutOffTime,
        string MonthEndCutOffTime,
        int JitterSeconds,
        int KeepaliveSeconds,
        int HeartbeatMinutes,
        string SyncApiUrl,
        string MinAgentVersion,
        string Transport);
}
