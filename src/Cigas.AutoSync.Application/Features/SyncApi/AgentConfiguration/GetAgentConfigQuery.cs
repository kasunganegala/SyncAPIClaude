using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.SyncApi.AgentConfiguration;

/// <summary>GET /api/v1/config: pull fallback for the agent's current settings (SAD 6.6.1).</summary>
public sealed record GetAgentConfigQuery(string OfficeId) : IQuery<AgentConfigResponse>;

/// <summary>Settings for the agent, including the minimum agent version so older agents update first (SAD 6.6.3).</summary>
public sealed record AgentConfigResponse(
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
    string Transport,
    DateTimeOffset NextSyncAt,
    IReadOnlyList<CommandMessage> PendingCommands);

internal sealed class GetAgentConfigQueryHandler(
    IAgentConfigurationService configurationService,
    ISyncScheduleCalculator schedule,
    ICommandQueue commandQueue,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options)
    : IQueryHandler<GetAgentConfigQuery, AgentConfigResponse>
{
    public async Task<Result<AgentConfigResponse>> Handle(GetAgentConfigQuery query, CancellationToken cancellationToken)
    {
        Result<EffectiveConfiguration> result = await configurationService.GetEffectiveAsync(query.OfficeId, cancellationToken);
        if (result.IsFailure)
        {
            return result.Error;
        }

        EffectiveConfiguration c = result.Value;
        IReadOnlyList<CommandMessage> pending = await commandQueue.TakeOutstandingAsync(
            query.OfficeId, options.Value.SyncApi.PendingCommandsInResponse, cancellationToken);

        return new AgentConfigResponse(
            c.ConfigVersion, c.SyncTimes, c.SlotWindowSeconds, c.CutOffTime, c.MonthEndCutOffTime,
            c.JitterSeconds, c.KeepaliveSeconds, c.HeartbeatMinutes, c.SyncApiUrl, c.MinAgentVersion, c.Transport,
            schedule.NextSyncAt(query.OfficeId, c, clock.Now),
            pending);
    }
}
