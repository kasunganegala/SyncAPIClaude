using System.Data;
using System.Text.Json;
using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Configuration;

/// <summary>PUT /api/v1/config/global: saves a new version and pushes it to all agents (Administrator).</summary>
public sealed record UpdateGlobalConfigCommand(GlobalConfigSettings Settings, string? Reason) : ICommand<ConfigChangeResult>;

internal sealed class UpdateGlobalConfigCommandValidator : AbstractValidator<UpdateGlobalConfigCommand>
{
    public UpdateGlobalConfigCommandValidator()
    {
        RuleFor(c => c.Settings).NotNull().WithMessage(ErrorMessages.General.Required)
            .SetValidator(new GlobalConfigSettingsValidator());
        RuleFor(c => c.Reason).MaximumLength(500).WithMessage(ErrorMessages.General.MaxLength);
    }
}

internal sealed class UpdateGlobalConfigCommandHandler(
    IStagingDbContext db,
    IAgentConfigurationService configurationService,
    ICommandQueue commandQueue,
    IDashboardNotifier notifier,
    IUserContext user,
    IRequestContext request,
    ISriLankaClock clock,
    ILogger<UpdateGlobalConfigCommandHandler> logger)
    : ICommandHandler<UpdateGlobalConfigCommand, ConfigChangeResult>
{
    public async Task<Result<ConfigChangeResult>> Handle(UpdateGlobalConfigCommand command, CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        AgentConfig? previous = await configurationService.GetCurrentGlobalAsync(cancellationToken);
        GlobalConfigSettings s = command.Settings;

        // Serializable: the new version is read as MAX(version) + 1, so concurrent changes must not interleave.
        // A conflicting change fails with a serialization error, which the API returns as 409.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var config = new AgentConfig
        {
            Version = await db.NextConfigVersionAsync(cancellationToken),
            SyncTimes = s.SyncTimes.Order(StringComparer.Ordinal).ToList(),
            SlotWindowSeconds = s.SlotWindowSeconds,
            CutOffTime = ConfigRules.ParseTime(s.CutOffTime),
            MonthEndCutOffTime = ConfigRules.ParseTime(s.MonthEndCutOffTime),
            JitterSeconds = s.JitterSeconds,
            KeepaliveSeconds = s.KeepaliveSeconds,
            HeartbeatMinutes = s.HeartbeatMinutes,
            SyncApiUrl = s.SyncApiUrl,
            MinAgentVersion = s.MinAgentVersion,
            ChangeReason = command.Reason,
            ChangedBy = user.UserName,
            ChangedAt = now
        };
        db.AgentConfigs.Add(config);

        // Older undelivered configuration pushes are replaced by the new one.
        await db.Commands
            .Where(c => c.Type == CommandTypes.ConfigPush && (c.Status == CommandStatuses.Pending || c.Status == CommandStatuses.Sent))
            .ExecuteUpdateAsync(
                u => u.SetProperty(c => c.Status, CommandStatuses.Expired)
                    .SetProperty(c => c.CompletedAt, now)
                    .SetProperty(c => c.Result, ErrorMessages.Command.Expired),
                cancellationToken);

        // Push to all active agents, each with its own effective settings.
        var agents = await db.AgentRegistries.AsNoTracking()
            .Where(a => a.Status == AgentRegistryStatuses.Active)
            .Select(a => new { a.OfficeId, a.Transport, a.AgentConfigOverride })
            .ToListAsync(cancellationToken);

        Guid broadcastId = Guid.CreateVersion7();
        foreach (var agent in agents)
        {
            EffectiveConfiguration effective = configurationService.Merge(config, agent.AgentConfigOverride, agent.Transport);
            JsonElement payload = configurationService.ToConfigPushPayload(effective);
            commandQueue.Enqueue(agent.OfficeId, CommandTypes.ConfigPush, payload, user.UserName, command.Reason, broadcastId);
        }

        db.AddAudit(now, user.UserName, AuditActions.GlobalConfigChanged, AuditTargetTypes.GlobalConfig, config.Version.ToString(System.Globalization.CultureInfo.InvariantCulture), null,
            previous is null ? null : GetGlobalConfigQueryHandler.ToResponse(previous, clock).Settings, s,
            command.Reason, AuditResults.Success, request);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        ApplicationLog.GlobalConfigChanged(logger, config.Version, user.UserName);
        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.ConfigurationChanged, null, null, new { config.Version }, clock.Now),
            cancellationToken);

        return new ConfigChangeResult(config.Version, agents.Count, null);
    }
}
