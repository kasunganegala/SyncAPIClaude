using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Configuration;

/// <summary>GET /api/v1/config/global.</summary>
public sealed record GetGlobalConfigQuery : IQuery<GlobalConfigResponse>;

internal sealed class GetGlobalConfigQueryHandler(IAgentConfigurationService configurationService, ISriLankaClock clock)
    : IQueryHandler<GetGlobalConfigQuery, GlobalConfigResponse>
{
    public async Task<Result<GlobalConfigResponse>> Handle(GetGlobalConfigQuery query, CancellationToken cancellationToken)
    {
        AgentConfig? global = await configurationService.GetCurrentGlobalAsync(cancellationToken);
        return global is null ? ConfigErrors.GlobalNotFound : ToResponse(global, clock);
    }

    internal static GlobalConfigResponse ToResponse(AgentConfig c, ISriLankaClock clock) => new(
        c.Version,
        new GlobalConfigSettings
        {
            SyncTimes = c.SyncTimes,
            SlotWindowSeconds = c.SlotWindowSeconds,
            CutOffTime = AgentConfigurationService.FormatTime(c.CutOffTime),
            MonthEndCutOffTime = AgentConfigurationService.FormatTime(c.MonthEndCutOffTime),
            JitterSeconds = c.JitterSeconds,
            KeepaliveSeconds = c.KeepaliveSeconds,
            HeartbeatMinutes = c.HeartbeatMinutes,
            SyncApiUrl = c.SyncApiUrl,
            MinAgentVersion = c.MinAgentVersion
        },
        c.ChangedBy,
        clock.ToLocal(c.ChangedAt),
        c.ChangeReason);
}
