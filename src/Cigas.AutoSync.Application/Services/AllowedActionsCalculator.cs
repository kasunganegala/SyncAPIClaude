namespace Cigas.AutoSync.Application.Services;

/// <summary>An action button and, when it is disabled, the tooltip that explains why (SAD 6.8.4).</summary>
public sealed record AllowedAction(string Action, bool Enabled, string? DisabledReason);

/// <summary>Row action enablement rules (SAD 6.8.4), checked again when an action is posted.</summary>
public static class AllowedActionsCalculator
{
    private static readonly IReadOnlySet<string> RetryBlocked = new HashSet<string>(StringComparer.Ordinal)
    {
        SyncStatuses.Synced, SyncStatuses.Received, SyncStatuses.Retrying
    };

    public static IReadOnlyList<AllowedAction> For(string? lastSyncStatus, string? agentStatus, string registryStatus, string role)
    {
        bool canAct = role is DashboardRoles.Administrator or DashboardRoles.OperationsOfficer;
        bool active = registryStatus == AgentRegistryStatuses.Active;

        AllowedAction Build(string action, bool ruleAllows, string ruleReason)
        {
            if (!canAct)
            {
                return new AllowedAction(action, false, ErrorMessages.ActionReasons.RoleCannotAct);
            }

            if (!active)
            {
                return new AllowedAction(action, false, ErrorMessages.ActionReasons.RegistryInactive);
            }

            return ruleAllows ? new AllowedAction(action, true, null) : new AllowedAction(action, false, ruleReason);
        }

        return
        [
            Build(DashboardActions.Retry, lastSyncStatus is not null && !RetryBlocked.Contains(lastSyncStatus), ErrorMessages.ActionReasons.RetryDisabled),
            Build(DashboardActions.Check, lastSyncStatus == SyncStatuses.Received, ErrorMessages.ActionReasons.CheckDisabled),
            Build(DashboardActions.ForceSync, lastSyncStatus != SyncStatuses.Synced, ErrorMessages.ActionReasons.ForceSyncDisabled),
            Build(DashboardActions.CheckStatus, true, string.Empty),
            Build(DashboardActions.ReconfigPush, agentStatus == AgentStatuses.Online, ErrorMessages.ActionReasons.ReconfigDisabled)
        ];
    }

    public static AllowedAction? Find(IReadOnlyList<AllowedAction> actions, string action) =>
        actions.FirstOrDefault(a => string.Equals(a.Action, action, StringComparison.Ordinal));
}
