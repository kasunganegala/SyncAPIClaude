namespace Cigas.AutoSync.Application.Abstractions.Data;

/// <summary>
/// Dashboard statistics, grouped by Sri Lanka business date in the database. Office scope is applied
/// to every query. Implemented in Infrastructure with EF Core LINQ, because grouping by business date
/// relies on the Npgsql translation of TimeZoneInfo.ConvertTimeBySystemTimeZoneId to AT TIME ZONE.
/// </summary>
public interface IStatisticsReader
{
    Task<IReadOnlyList<DailyRows>> RowsAppliedPerDayAsync(DateOnly from, DateOnly to, string? scopeHeadOfficeId, CancellationToken cancellationToken);

    Task<long> RowsAppliedBetweenAsync(DateTime fromUtc, DateTime toUtc, string? scopeHeadOfficeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<OfficeRows>> TopByRowsAsync(DateOnly from, DateOnly to, int count, string? scopeHeadOfficeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<OfficeFailures>> TopByFailuresAsync(DateOnly from, DateOnly to, int count, string? scopeHeadOfficeId, CancellationToken cancellationToken);
}

public sealed record DailyRows(DateOnly BusinessDate, long Rows);

public sealed record OfficeRows(string OfficeId, string OfficeName, long Rows);

public sealed record OfficeFailures(
    string OfficeId,
    string OfficeName,
    long Total,
    long RejectedBatches,
    long FailedSendSlots,
    long NotTalliedChecks,
    long DayEndFailures,
    long MonthEndFailures,
    DateTime? LastFailureAt);
