using System.Data;
using System.Text.Json;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.ConfigManager.Configuration;

/// <summary>
/// PUT /api/v1/config/offices/{id}: sets (or clears, when <paramref name="Settings"/> is null or empty)
/// the per-office override and pushes the result to that agent (Administrator).
/// </summary>
public sealed record SetOfficeOverrideCommand(string OfficeId, IReadOnlyDictionary<string, JsonElement>? Settings, string? Reason)
    : ICommand<ConfigChangeResult>;

internal sealed class SetOfficeOverrideCommandValidator : AbstractValidator<SetOfficeOverrideCommand>
{
    public SetOfficeOverrideCommandValidator()
    {
        RuleFor(c => c.OfficeId).NotEmpty().WithMessage(ErrorMessages.General.Required);
        RuleFor(c => c.Reason).MaximumLength(500).WithMessage(ErrorMessages.General.MaxLength);
        RuleForEach(c => c.Settings).Must(BeValidSetting).WithMessage(ErrorMessages.General.InvalidValue);
    }

    private static bool BeValidSetting(KeyValuePair<string, JsonElement> setting)
    {
        JsonElement v = setting.Value;
        return setting.Key switch
        {
            OverrideSettingNames.SyncTimes => v.ValueKind == JsonValueKind.Array
                && ConfigRules.AreTimes(v.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString()! : string.Empty)),
            OverrideSettingNames.SlotWindowSeconds or OverrideSettingNames.KeepaliveSeconds or OverrideSettingNames.HeartbeatMinutes
                => v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int n) && n > 0,
            OverrideSettingNames.JitterSeconds => v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int j) && j >= 0,
            OverrideSettingNames.CutOffTime or OverrideSettingNames.MonthEndCutOffTime
                => v.ValueKind == JsonValueKind.String && ConfigRules.IsTime(v.GetString()),
            OverrideSettingNames.SyncApiUrl => v.ValueKind == JsonValueKind.String && ConfigRules.IsHttpsUrl(v.GetString()),
            OverrideSettingNames.MinAgentVersion => v.ValueKind == JsonValueKind.String && ConfigRules.IsVersion(v.GetString()),
            OverrideSettingNames.Transport => v.ValueKind == JsonValueKind.String && AgentTransports.All.Contains(v.GetString()!),
            _ => false
        };
    }
}

internal sealed class SetOfficeOverrideCommandHandler(
    IStagingDbContext db,
    IAgentConfigurationService configurationService,
    ICommandQueue commandQueue,
    IDashboardNotifier notifier,
    IUserContext user,
    IRequestContext request,
    ISriLankaClock clock,
    ILogger<SetOfficeOverrideCommandHandler> logger)
    : ICommandHandler<SetOfficeOverrideCommand, ConfigChangeResult>
{
    public async Task<Result<ConfigChangeResult>> Handle(SetOfficeOverrideCommand command, CancellationToken cancellationToken)
    {
        AgentRegistry? agent = await db.AgentRegistries.FirstOrDefaultAsync(a => a.OfficeId == command.OfficeId, cancellationToken);
        if (agent is null)
        {
            return AgentErrors.NotFound(command.OfficeId);
        }

        AgentConfig? global = await configurationService.GetCurrentGlobalAsync(cancellationToken);
        if (global is null)
        {
            return ConfigErrors.GlobalNotFound;
        }

        DateTime now = clock.UtcNow;
        bool clear = command.Settings is null || command.Settings.Count == 0;
        AgentConfigOverride? existing = await db.AgentConfigOverrides.FirstOrDefaultAsync(o => o.OfficeId == command.OfficeId, cancellationToken);
        if (clear && existing is null)
        {
            return ConfigErrors.OverrideNotFound(command.OfficeId);
        }

        string? oldSettings = existing?.SettingsJson;

        // Serializable: the new version is read as MAX(version) + 1, so concurrent changes must not interleave.
        // A conflicting change fails with a serialization error, which the API returns as 409.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        int version = clear ? global.Version : await db.NextConfigVersionAsync(cancellationToken);
        AgentConfigOverride? current = null;
        if (clear)
        {
            db.AgentConfigOverrides.Remove(existing!);
        }
        else
        {
            current = existing ?? new AgentConfigOverride { OfficeId = command.OfficeId };
            current.Version = version;
            current.SettingsJson = JsonSerializer.Serialize(command.Settings, JsonDefaults.Options);
            current.ChangeReason = command.Reason;
            current.ChangedBy = user.UserName;
            current.ChangedAt = now;
            if (existing is null)
            {
                db.AgentConfigOverrides.Add(current);
            }

            // Transport is also kept on the registry because the gateway and status rules read it there.
            if (command.Settings!.TryGetValue(OverrideSettingNames.Transport, out JsonElement transport))
            {
                agent.Transport = transport.GetString()!;
                agent.UpdatedAt = now;
            }
        }

        // Older undelivered pushes to this office are replaced.
        await db.Commands
            .Where(c => c.OfficeId == command.OfficeId && c.Type == CommandTypes.ConfigPush
                        && (c.Status == CommandStatuses.Pending || c.Status == CommandStatuses.Sent))
            .ExecuteUpdateAsync(
                u => u.SetProperty(c => c.Status, CommandStatuses.Expired)
                    .SetProperty(c => c.CompletedAt, now)
                    .SetProperty(c => c.Result, ErrorMessages.Command.Expired),
                cancellationToken);

        EffectiveConfiguration effective = configurationService.Merge(global, current, agent.Transport);
        Command push = commandQueue.Enqueue(command.OfficeId, CommandTypes.ConfigPush,
            configurationService.ToConfigPushPayload(effective), user.UserName, command.Reason);

        db.AddAudit(now, user.UserName, clear ? AuditActions.OfficeOverrideCleared : AuditActions.OfficeOverrideSet,
            AuditTargetTypes.OfficeConfig, command.OfficeId, command.OfficeId,
            oldSettings is null ? null : JsonSerializer.Deserialize<JsonElement>(oldSettings, JsonDefaults.Options),
            command.Settings, command.Reason, AuditResults.Success, request);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        if (clear)
        {
            ApplicationLog.OfficeOverrideCleared(logger, command.OfficeId, user.UserName);
        }
        else
        {
            ApplicationLog.OfficeOverrideChanged(logger, command.OfficeId, version, user.UserName);
        }

        await notifier.PublishAsync(
            new DashboardEvent(DashboardEventTypes.ConfigurationChanged, command.OfficeId, agent.HeadOfficeId, new { version }, clock.Now),
            cancellationToken);

        return new ConfigChangeResult(version, 1, push.CommandId);
    }
}
