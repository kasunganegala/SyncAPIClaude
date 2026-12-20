using Cigas.AutoSync.Application.Services;
using FluentValidation;

namespace Cigas.AutoSync.Application.Features.Dashboard.Statistics;

/// <summary>GET /api/v1/dashboard/stats/rows?period=: total rows synced and the 14-day series (SAD 6.8.5).</summary>
public sealed record GetRowStatsQuery(string Period) : IQuery<RowStatsResponse>;

/// <param name="ChangeVersusPreviousDay">Rows today minus rows yesterday up to the same time.</param>
public sealed record RowStatsResponse(
    string Period,
    DateOnly From,
    DateOnly To,
    long TotalRows,
    long RowsToday,
    long ChangeVersusPreviousDay,
    IReadOnlyList<DailyRows> Sparkline);

internal sealed class GetRowStatsQueryValidator : AbstractValidator<GetRowStatsQuery>
{
    public GetRowStatsQueryValidator()
    {
        RuleFor(q => q.Period).Must(StatPeriods.All.Contains).WithMessage(ErrorMessages.General.InvalidValue);
    }
}

internal sealed class GetRowStatsQueryHandler(
    IStatisticsReader reader,
    IUserContext user,
    ISriLankaClock clock,
    IOptions<SyncApiConfigurations> options)
    : IQueryHandler<GetRowStatsQuery, RowStatsResponse>
{
    public async Task<Result<RowStatsResponse>> Handle(GetRowStatsQuery query, CancellationToken cancellationToken)
    {
        DashboardSettings settings = options.Value.Dashboard;
        string? scope = user.Role == DashboardRoles.HeadOfficeUser ? user.HeadOfficeId : null;
        DateOnly today = clock.Today;
        (DateOnly from, DateOnly to) = DashboardPeriods.Resolve(query.Period, today, settings.FinancialYearStartMonth);

        IReadOnlyList<DailyRows> periodRows = await reader.RowsAppliedPerDayAsync(from, to, scope, cancellationToken);
        DateOnly sparkFrom = today.AddDays(-(settings.SparklineDays - 1));
        IReadOnlyList<DailyRows> spark = await reader.RowsAppliedPerDayAsync(sparkFrom, today, scope, cancellationToken);

        // Fill missing days with zero so the sparkline always has one point per day.
        Dictionary<DateOnly, long> byDay = spark.ToDictionary(d => d.BusinessDate, d => d.Rows);
        List<DailyRows> series = Enumerable.Range(0, settings.SparklineDays)
            .Select(i => sparkFrom.AddDays(i))
            .Select(d => new DailyRows(d, byDay.GetValueOrDefault(d)))
            .ToList();

        // Change against the same time on the previous day.
        DateTime nowUtc = clock.UtcNow;
        DateTime todayStartUtc = clock.ToUtc(today, TimeOnly.MinValue);
        DateTime yesterdayStartUtc = clock.ToUtc(today.AddDays(-1), TimeOnly.MinValue);
        long rowsToday = await reader.RowsAppliedBetweenAsync(todayStartUtc, nowUtc, scope, cancellationToken);
        long rowsYesterdaySameTime = await reader.RowsAppliedBetweenAsync(yesterdayStartUtc, nowUtc.AddDays(-1), scope, cancellationToken);

        return new RowStatsResponse(query.Period.ToLowerInvariant(), from, to, periodRows.Sum(r => r.Rows), rowsToday,
            rowsToday - rowsYesterdaySameTime, series);
    }
}
