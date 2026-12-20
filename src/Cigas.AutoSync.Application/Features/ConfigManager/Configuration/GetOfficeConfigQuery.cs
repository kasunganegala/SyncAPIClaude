using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Configuration;

/// <summary>GET /api/v1/config/offices/{id}: effective settings with their source (global or override).</summary>
public sealed record GetOfficeConfigQuery(string OfficeId) : IQuery<OfficeConfigResponse>;

internal sealed class GetOfficeConfigQueryHandler(
    IStagingDbContext db,
    IOfficeScope scope,
    IAgentConfigurationService configurationService,
    ISriLankaClock clock)
    : IQueryHandler<GetOfficeConfigQuery, OfficeConfigResponse>
{
    public async Task<Result<OfficeConfigResponse>> Handle(GetOfficeConfigQuery query, CancellationToken cancellationToken)
    {
        Result<AgentRegistry> agent = await scope.EnsureAsync(query.OfficeId, cancellationToken);
        if (agent.IsFailure)
        {
            return agent.Error;
        }

        Result<EffectiveConfiguration> effective = await configurationService.GetEffectiveAsync(query.OfficeId, cancellationToken);
        if (effective.IsFailure)
        {
            return effective.Error;
        }

        AgentConfigOverride? configOverride = await db.AgentConfigOverrides.AsNoTracking()
            .FirstOrDefaultAsync(o => o.OfficeId == query.OfficeId, cancellationToken);
        int? agentVersion = await db.AgentStatusCurrents.AsNoTracking()
            .Where(s => s.OfficeId == query.OfficeId)
            .Select(s => s.ConfigVersion)
            .FirstOrDefaultAsync(cancellationToken);

        EffectiveConfiguration c = effective.Value;
        var settings = new Dictionary<string, EffectiveSetting>(StringComparer.Ordinal)
        {
            [OverrideSettingNames.SyncTimes] = new(c.SyncTimes, c.Sources[OverrideSettingNames.SyncTimes]),
            [OverrideSettingNames.SlotWindowSeconds] = new(c.SlotWindowSeconds, c.Sources[OverrideSettingNames.SlotWindowSeconds]),
            [OverrideSettingNames.CutOffTime] = new(c.CutOffTime, c.Sources[OverrideSettingNames.CutOffTime]),
            [OverrideSettingNames.MonthEndCutOffTime] = new(c.MonthEndCutOffTime, c.Sources[OverrideSettingNames.MonthEndCutOffTime]),
            [OverrideSettingNames.JitterSeconds] = new(c.JitterSeconds, c.Sources[OverrideSettingNames.JitterSeconds]),
            [OverrideSettingNames.KeepaliveSeconds] = new(c.KeepaliveSeconds, c.Sources[OverrideSettingNames.KeepaliveSeconds]),
            [OverrideSettingNames.HeartbeatMinutes] = new(c.HeartbeatMinutes, c.Sources[OverrideSettingNames.HeartbeatMinutes]),
            [OverrideSettingNames.SyncApiUrl] = new(c.SyncApiUrl, c.Sources[OverrideSettingNames.SyncApiUrl]),
            [OverrideSettingNames.MinAgentVersion] = new(c.MinAgentVersion, c.Sources[OverrideSettingNames.MinAgentVersion]),
            [OverrideSettingNames.Transport] = new(c.Transport, c.Sources[OverrideSettingNames.Transport])
        };

        return new OfficeConfigResponse(
            query.OfficeId,
            c.ConfigVersion,
            c.GlobalVersion,
            c.OverrideVersion,
            agentVersion,
            settings,
            configOverride?.ChangedBy,
            clock.ToLocal(configOverride?.ChangedAt));
    }
}
