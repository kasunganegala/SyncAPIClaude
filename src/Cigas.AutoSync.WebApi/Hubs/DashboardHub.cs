using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Cigas.AutoSync.WebApi.Hubs;

/// <summary>Methods the server calls on dashboard clients.</summary>
public interface IDashboardClient
{
    Task DashboardEvent(DashboardEvent dashboardEvent);
}

/// <summary>
/// Live dashboard updates (/hubs/dashboard). Clients join groups by office scope, so head office users only
/// receive events for their offices and Treasury viewers only receive summary refreshes (SAD 6.11).
/// </summary>
[Authorize(Policy = PolicyNames.DashboardViewer, AuthenticationSchemes = AuthenticationSchemes.DashboardCookie)]
public sealed class DashboardHub : Hub<IDashboardClient>
{
    /// <summary>URL the hub is mapped to.</summary>
    public const string Route = "/hubs/dashboard";

    public override async Task OnConnectedAsync()
    {
        ClaimsPrincipal? user = Context.User;
        string? role = user?.FindFirstValue(ClaimTypes.Role);
        string group = role switch
        {
            DashboardRoles.HeadOfficeUser => HubGroups.HeadOfficePrefix + user!.FindFirstValue(ClaimNames.HeadOfficeId),
            DashboardRoles.TreasuryViewer => HubGroups.SummaryOnly,
            _ => HubGroups.AllOffices
        };

        await Groups.AddToGroupAsync(Context.ConnectionId, group);
        if (role == DashboardRoles.HeadOfficeUser)
        {
            // Head office users also receive global events (summary refresh, configuration).
            await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.ScopedOffices);
        }
        await base.OnConnectedAsync();
    }
}
