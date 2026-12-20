namespace Cigas.AutoSync.Application.Features.Dashboard;

/// <summary>Page filters shared by the summary and the agent list (SAD 6.8.3).</summary>
public sealed record DashboardFilter
{
    /// <summary>Business date (Sri Lanka) for date-based figures; defaults to today.</summary>
    public DateOnly? Date { get; init; }

    public string? HeadOfficeId { get; init; }

    public string? OfficeType { get; init; }

    public string? AgentStatus { get; init; }

    /// <summary>Search text on office ID, name or location.</summary>
    public string? Q { get; init; }
}

internal static class DashboardFilterExtensions
{
    public static IQueryable<VAgentOverview> ApplyFilter(this IQueryable<VAgentOverview> agents, DashboardFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.HeadOfficeId))
        {
            agents = agents.Where(a => a.HeadOfficeId == filter.HeadOfficeId);
        }

        if (!string.IsNullOrWhiteSpace(filter.OfficeType))
        {
            string type = filter.OfficeType.ToUpperInvariant();
            agents = agents.Where(a => a.OfficeType == type);
        }

        if (!string.IsNullOrWhiteSpace(filter.AgentStatus))
        {
            string status = filter.AgentStatus.ToUpperInvariant();
            agents = agents.Where(a => (a.AgentStatus ?? AgentStatuses.Unknown) == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            string q = filter.Q.Trim().ToLowerInvariant();
            agents = agents.Where(a => a.OfficeId!.ToLower().Contains(q)
                                       || a.OfficeName!.ToLower().Contains(q)
                                       || (a.Location ?? string.Empty).ToLower().Contains(q));
        }

        return agents;
    }
}
