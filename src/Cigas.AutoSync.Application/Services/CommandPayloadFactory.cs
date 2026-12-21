using System.Text.Json;
using Cigas.AutoSync.Application.Common;

namespace Cigas.AutoSync.Application.Services;

/// <summary>Options a user can give for a command. Payloads are built on the server, never passed through.</summary>
public sealed record CommandOptions
{
    /// <summary>SYNC_NOW mode: RETRY (default) or FORCE.</summary>
    public string? Mode { get; init; }

    /// <summary>UPDATE_AGENT: version to install.</summary>
    public string? AgentVersion { get; init; }

    /// <summary>UPDATE_AGENT: HTTPS download URL of the signed installer.</summary>
    public string? DownloadUrl { get; init; }

    /// <summary>UPDATE_AGENT: SHA-256 of the installer.</summary>
    public string? FileHash { get; init; }
}

/// <summary>
/// Builds command payloads from a fixed set of message types; no arbitrary commands, scripts or SQL
/// (SAD 6.9.8). Also decides which roles may send which commands (SAD 6.11).
/// </summary>
public interface ICommandPayloadFactory
{
    bool RoleCanSend(string role, string commandType);

    Task<Result<JsonElement?>> BuildAsync(string officeId, string commandType, CommandOptions options, CancellationToken cancellationToken);
}

internal sealed class CommandPayloadFactory(
    IAgentConfigurationService configurationService,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> settings) : ICommandPayloadFactory
{
    private static readonly IReadOnlySet<string> OperationsOfficerCommands = new HashSet<string>(StringComparer.Ordinal)
    {
        CommandTypes.SyncNow, CommandTypes.Ping, CommandTypes.ConfigPush
    };

    public bool RoleCanSend(string role, string commandType) => role switch
    {
        DashboardRoles.Administrator => CommandTypes.All.Contains(commandType),
        DashboardRoles.OperationsOfficer => OperationsOfficerCommands.Contains(commandType),
        _ => false
    };

    public async Task<Result<JsonElement?>> BuildAsync(string officeId, string commandType, CommandOptions options, CancellationToken cancellationToken)
    {
        switch (commandType)
        {
            case CommandTypes.ConfigPush:
                Result<EffectiveConfiguration> configuration = await configurationService.GetEffectiveAsync(officeId, cancellationToken);
                return configuration.IsFailure
                    ? Result.Failure<JsonElement?>(configuration.Error)
                    : configurationService.ToConfigPushPayload(configuration.Value);

            case CommandTypes.SyncNow:
                string mode = string.IsNullOrWhiteSpace(options.Mode) ? SyncNowModes.Retry : options.Mode.ToUpperInvariant();
                if (mode is not (SyncNowModes.Retry or SyncNowModes.Force))
                {
                    return Result.Failure<JsonElement?>(GeneralErrors.Validation(nameof(options.Mode), ErrorMessages.General.InvalidValue));
                }

                return JsonSerializer.SerializeToElement(new { mode }, JsonDefaults.Options);

            case CommandTypes.Resync:
                // A resync covers only the open financial year.
                return JsonSerializer.SerializeToElement(new { finYear = OpenFinancialYear() }, JsonDefaults.Options);

            case CommandTypes.UpdateAgent:
                if (string.IsNullOrWhiteSpace(options.AgentVersion) || !Version.TryParse(options.AgentVersion, out _))
                {
                    return Result.Failure<JsonElement?>(GeneralErrors.Validation(nameof(options.AgentVersion), ErrorMessages.General.InvalidVersion));
                }

                if (!Uri.TryCreate(options.DownloadUrl, UriKind.Absolute, out Uri? url) || url.Scheme != Uri.UriSchemeHttps)
                {
                    return Result.Failure<JsonElement?>(GeneralErrors.Validation(nameof(options.DownloadUrl), ErrorMessages.General.InvalidUrl));
                }

                return JsonSerializer.SerializeToElement(
                    new { agentVersion = options.AgentVersion, downloadUrl = url.ToString(), fileHash = options.FileHash },
                    JsonDefaults.Options);

            case CommandTypes.Ping:
                return Result.Success<JsonElement?>(null);

            default:
                return Result.Failure<JsonElement?>(GeneralErrors.Validation(nameof(commandType), ErrorMessages.General.InvalidValue));
        }
    }

    private int OpenFinancialYear()
    {
        DateOnly today = clock.Today;
        int startMonth = settings.Value.Dashboard.FinancialYearStartMonth;
        return startMonth <= 1 || today.Month >= startMonth ? today.Year : today.Year - 1;
    }
}
