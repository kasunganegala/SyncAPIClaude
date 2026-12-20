namespace Cigas.AutoSync.Application.Services;

/// <summary>
/// Office scope of the signed-in user, enforced on the server in every query (SAD 6.11).
/// Head office users see their head office and its sub offices; other roles see all offices.
/// </summary>
public interface IOfficeScope
{
    IQueryable<AgentRegistry> Apply(IQueryable<AgentRegistry> agents);

    IQueryable<VAgentOverview> Apply(IQueryable<VAgentOverview> agents);

    /// <summary>Fails with NotFound or Forbidden when the office is unknown or outside the user's scope.</summary>
    Task<Result<AgentRegistry>> EnsureAsync(string officeId, CancellationToken cancellationToken);
}

internal sealed class OfficeScope(IStagingDbContext db, IUserContext user) : IOfficeScope
{
    private string? ScopeHeadOfficeId => user.Role == DashboardRoles.HeadOfficeUser ? user.HeadOfficeId ?? string.Empty : null;

    public IQueryable<AgentRegistry> Apply(IQueryable<AgentRegistry> agents)
    {
        string? scope = ScopeHeadOfficeId;
        return scope is null ? agents : agents.Where(a => a.HeadOfficeId == scope);
    }

    public IQueryable<VAgentOverview> Apply(IQueryable<VAgentOverview> agents)
    {
        string? scope = ScopeHeadOfficeId;
        return scope is null ? agents : agents.Where(a => a.HeadOfficeId == scope);
    }

    public async Task<Result<AgentRegistry>> EnsureAsync(string officeId, CancellationToken cancellationToken)
    {
        AgentRegistry? agent = await db.AgentRegistries.AsNoTracking().FirstOrDefaultAsync(a => a.OfficeId == officeId, cancellationToken);
        if (agent is null)
        {
            return AgentErrors.NotFound(officeId);
        }

        string? scope = ScopeHeadOfficeId;
        return scope is not null && agent.HeadOfficeId != scope ? DashboardErrors.OfficeOutOfScope(officeId) : agent;
    }
}
