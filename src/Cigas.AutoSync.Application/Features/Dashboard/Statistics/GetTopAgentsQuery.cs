using Cigas.AutoSync.Application.Services;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.Dashboard.Statistics;

/// <summary>GET /api/v1/dashboard/stats/top?metric=rows|failures&amp;period=&amp;n=5 (SAD 6.8.5).</summary>
public sealed record GetTopAgentsQuery(string Metric, string Period, int? Count) : IQuery<TopAgentsResponse>;

public sealed record TopAgentsResponse(
    string Metric,
    string Period,
    DateOnly From,
    DateOnly To,
    IReadOnlyList<OfficeRows> ByRows,
    IReadOnlyList<OfficeFailures> ByFailures);

internal sealed class GetTopAgentsQueryValidator : AbstractValidator<GetTopAgentsQuery>
{
    public GetTopAgentsQueryValidator(IOptions<SyncApiConfigurations> options)
    {
        RuleFor(q => q.Metric).Must(StatMetrics.All.Contains).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(q => q.Period).Must(StatPeriods.All.Contains).WithMessage(ErrorMessages.General.InvalidValue);
        RuleFor(q => q.Count).InclusiveBetween(1, options.Value.Dashboard.MaxTopCount).When(q => q.Count.HasValue)
            .WithMessage(ErrorMessages.General.InvalidValue);
    }
}

internal sealed class GetTopAgentsQueryHandler(
    IStatisticsReader reader,
    IUserContext user,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options)
    : IQueryHandler<GetTopAgentsQuery, TopAgentsResponse>
{
    public async Task<Result<TopAgentsResponse>> Handle(GetTopAgentsQuery query, CancellationToken cancellationToken)
    {
        DashboardSettings settings = options.Value.Dashboard;
        string? scope = user.Role == DashboardRoles.HeadOfficeUser ? user.HeadOfficeId : null;
        (DateOnly from, DateOnly to) = DashboardPeriods.Resolve(query.Period, clock.Today, settings.FinancialYearStartMonth);
        int count = query.Count ?? settings.DefaultTopCount;
        bool rows = string.Equals(query.Metric, StatMetrics.Rows, StringComparison.OrdinalIgnoreCase);

        IReadOnlyList<OfficeRows> byRows = rows ? await reader.TopByRowsAsync(from, to, count, scope, cancellationToken) : [];
        IReadOnlyList<OfficeFailures> byFailures = rows ? [] : await reader.TopByFailuresAsync(from, to, count, scope, cancellationToken);

        return new TopAgentsResponse(query.Metric.ToLowerInvariant(), query.Period.ToLowerInvariant(), from, to, byRows, byFailures);
    }
}
