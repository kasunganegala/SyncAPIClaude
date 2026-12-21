using Cigas.AutoSync.Application.Features.ConfigManager.Commands;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.Dashboard.Actions;

/// <summary>
/// Re-checks role, office scope and the enablement rule, then sends the command through the
/// Configuration Manager (SAD 6.8.4, 6.8.6). Every action is written to the audit log.
/// </summary>
internal interface IDashboardActionRunner
{
    Task<Result<AgentActionResponse>> RunAsync(string officeId, string action, string? reason, bool waitForPing, CancellationToken cancellationToken);
}

internal sealed class DashboardActionRunner(
    IStagingDbContext db,
    IOfficeScope scope,
    ICommandIssuer issuer,
    IAgentPinger pinger,
    IUserContext user) : IDashboardActionRunner
{
    public async Task<Result<AgentActionResponse>> RunAsync(string officeId, string action, string? reason, bool waitForPing, CancellationToken cancellationToken)
    {
        Result<AgentRegistry> registry = await scope.EnsureAsync(officeId, cancellationToken);
        if (registry.IsFailure)
        {
            return registry.Error;
        }

        var status = await db.AgentStatusCurrents.AsNoTracking()
            .Where(s => s.OfficeId == officeId)
            .Select(s => new { s.LastSyncStatus, s.AgentStatus })
            .FirstOrDefaultAsync(cancellationToken);

        IReadOnlyList<AllowedAction> allowed = AllowedActionsCalculator.For(
            status?.LastSyncStatus, status?.AgentStatus ?? AgentStatuses.Unknown, registry.Value.Status, user.Role);
        AllowedAction? rule = AllowedActionsCalculator.Find(allowed, action);
        if (rule is null || !rule.Enabled)
        {
            return DashboardErrors.ActionNotAllowed(action, officeId, rule?.DisabledReason ?? ErrorMessages.General.InvalidValue);
        }

        if (action == DashboardActions.CheckStatus && waitForPing)
        {
            Result<PingResponse> ping = await pinger.PingAsync(officeId, reason, AuditActions.DashboardAction, cancellationToken);
            return ping.IsFailure
                ? ping.Error
                : new AgentActionResponse(officeId, action, ping.Value.CommandId, CommandTypes.Ping,
                    ping.Value.Responded ? CommandStatuses.Acked : CommandStatuses.Pending, ping.Value);
        }

        (string type, CommandOptions options) = action switch
        {
            DashboardActions.Retry => (CommandTypes.SyncNow, new CommandOptions { Mode = SyncNowModes.Retry }),
            DashboardActions.ForceSync => (CommandTypes.SyncNow, new CommandOptions { Mode = SyncNowModes.Force }),
            DashboardActions.ReconfigPush => (CommandTypes.ConfigPush, new CommandOptions()),
            _ => (CommandTypes.Ping, new CommandOptions())
        };

        Result<Command> issued = await issuer.IssueAsync(officeId, type, options, reason, AuditActions.DashboardAction, cancellationToken);
        return issued.IsFailure
            ? issued.Error
            : new AgentActionResponse(officeId, action, issued.Value.CommandId, type, issued.Value.Status, null);
    }
}
