using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Services;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.Dashboard.Agents;

/// <summary>GET /api/v1/dashboard/agents: paged agent list with filters and allowed actions (SAD 6.8.3, 6.8.6).</summary>
public sealed record GetAgentsQuery : IQuery<PagedResult<AgentListItem>>
{
    public DashboardFilter Filter { get; init; } = new();

    public string? SyncStatus { get; init; }

    public string? Flag { get; init; }

    /// <summary>Sort field (officeId, officeName, lastSyncAt, agentStatus, lastSyncStatus); prefix with '-' for descending.</summary>
    public string? Sort { get; init; }

    public int Page { get; init; } = 1;

    public int? PageSize { get; init; }

    /// <summary>CSV export: all matching rows, ignoring paging.</summary>
    public bool ExportAll { get; init; }
}

public sealed record AgentListItem(
    string OfficeId,
    string OfficeName,
    string? Location,
    string OfficeType,
    string? HeadOfficeId,
    string AgentStatus,
    DateTimeOffset? LastSyncAt,
    string? LastSyncStatus,
    IReadOnlyList<string> Flags,
    string? PendingCommandType,
    string? AgentVersion,
    IReadOnlyList<AllowedAction> AllowedActions);

internal sealed class GetAgentsQueryValidator : AbstractValidator<GetAgentsQuery>
{
    public GetAgentsQueryValidator(IOptions<SyncApiConfigurations> options)
    {
        RuleFor(q => q.Page).GreaterThan(0).WithMessage(ErrorMessages.General.MustBePositive);
        RuleFor(q => q.PageSize).InclusiveBetween(1, options.Value.Dashboard.MaxPageSize).When(q => q.PageSize.HasValue)
            .WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(q => q.SyncStatus!).Must(s => SyncStatuses.PiePriority.Contains(s.ToUpperInvariant()))
            .When(q => !string.IsNullOrWhiteSpace(q.SyncStatus)).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(q => q.Flag!).Must(f => AlertFlags.All.Contains(f.ToUpperInvariant()))
            .When(q => !string.IsNullOrWhiteSpace(q.Flag)).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(q => q.Filter.AgentStatus!).Must(s => AgentStatuses.All.Contains(s.ToUpperInvariant()))
            .When(q => !string.IsNullOrWhiteSpace(q.Filter.AgentStatus)).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(q => q.Filter.OfficeType!).Must(s => OfficeTypes.All.Contains(s.ToUpperInvariant()))
            .When(q => !string.IsNullOrWhiteSpace(q.Filter.OfficeType)).WithMessage(ErrorMessages.General.InvalidValue);
    }
}

internal sealed class GetAgentsQueryHandler(
    IStagingDbContext db,
    IOfficeScope scope,
    IUserContext user,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options)
    : IQueryHandler<GetAgentsQuery, PagedResult<AgentListItem>>
{
    private const int ExportLimit = 10_000;

    public async Task<Result<PagedResult<AgentListItem>>> Handle(GetAgentsQuery query, CancellationToken cancellationToken)
    {
        IQueryable<VAgentOverview> agents = scope.Apply(db.VAgentOverviews.AsNoTracking()).ApplyFilter(query.Filter);

        if (!string.IsNullOrWhiteSpace(query.SyncStatus))
        {
            string status = query.SyncStatus.ToUpperInvariant();
            agents = agents.Where(a => a.LastSyncStatus == status);
        }

        agents = (query.Flag?.ToUpperInvariant()) switch
        {
            AlertFlags.Rejected => agents.Where(a => a.FlagRejected == true),
            AlertFlags.Delayed => agents.Where(a => a.FlagDelayed == true),
            AlertFlags.NotClosed => agents.Where(a => a.FlagNotClosed == true),
            AlertFlags.NotStarted => agents.Where(a => a.FlagNotStarted == true),
            _ => agents
        };

        int total = await agents.CountAsync(cancellationToken);
        int pageSize = query.ExportAll ? ExportLimit : query.PageSize ?? options.Value.Dashboard.DefaultPageSize;
        int page = query.ExportAll ? 1 : query.Page;

        List<VAgentOverview> rows = await Sort(agents, query.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        List<AgentListItem> items = rows.Select(a => ToItem(a, user.Role, clock)).ToList();
        return new PagedResult<AgentListItem>(items, page, pageSize, total);
    }

    internal static AgentListItem ToItem(VAgentOverview a, string role, ISriLankaClock clock)
    {
        var flags = new List<string>();
        if (a.FlagRejected == true) { flags.Add(AlertFlags.Rejected); }
        if (a.FlagDelayed == true) { flags.Add(AlertFlags.Delayed); }
        if (a.FlagNotClosed == true) { flags.Add(AlertFlags.NotClosed); }
        if (a.FlagNotStarted == true) { flags.Add(AlertFlags.NotStarted); }

        string agentStatus = a.AgentStatus ?? AgentStatuses.Unknown;
        return new AgentListItem(
            a.OfficeId!, a.OfficeName!, a.Location, a.OfficeType!, a.HeadOfficeId, agentStatus,
            clock.ToLocal(a.LastSyncAt), a.LastSyncStatus, flags, a.PendingCommandType, a.AgentVersion,
            AllowedActionsCalculator.For(a.LastSyncStatus, agentStatus, a.RegistryStatus!, role));
    }

    private static IQueryable<VAgentOverview> Sort(IQueryable<VAgentOverview> agents, string? sort)
    {
        bool descending = sort?.StartsWith('-') == true;
        string field = (sort?.TrimStart('-') ?? string.Empty).ToLowerInvariant();
        return (field, descending) switch
        {
            ("officename", false) => agents.OrderBy(a => a.OfficeName).ThenBy(a => a.OfficeId),
            ("officename", true) => agents.OrderByDescending(a => a.OfficeName).ThenBy(a => a.OfficeId),
            ("lastsyncat", false) => agents.OrderBy(a => a.LastSyncAt).ThenBy(a => a.OfficeId),
            ("lastsyncat", true) => agents.OrderByDescending(a => a.LastSyncAt).ThenBy(a => a.OfficeId),
            ("agentstatus", false) => agents.OrderBy(a => a.AgentStatus).ThenBy(a => a.OfficeId),
            ("agentstatus", true) => agents.OrderByDescending(a => a.AgentStatus).ThenBy(a => a.OfficeId),
            ("lastsyncstatus", false) => agents.OrderBy(a => a.LastSyncStatus).ThenBy(a => a.OfficeId),
            ("lastsyncstatus", true) => agents.OrderByDescending(a => a.LastSyncStatus).ThenBy(a => a.OfficeId),
            (_, true) => agents.OrderByDescending(a => a.OfficeId),
            _ => agents.OrderBy(a => a.OfficeId)
        };
    }
}
