namespace Cigas.AutoSync.Application.Features.Dashboard.Statistics;

/// <summary>
/// Statistics read with SQL so that dates are grouped by Sri Lanka business date in the database.
/// Office scope is applied to every query.
/// </summary>
internal interface IStatisticsReader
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

internal sealed class StatisticsReader(IStagingDbContext db, IOptions<SyncApiConfigurations> options) : IStatisticsReader
{
    private string TimeZoneId => options.Value.TimeZone.Id;

    public async Task<IReadOnlyList<DailyRows>> RowsAppliedPerDayAsync(DateOnly from, DateOnly to, string? scope, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<DailyRows>(
            $"""
             SELECT (b.applied_at AT TIME ZONE {TimeZoneId})::date AS "BusinessDate", COALESCE(SUM(b.row_count), 0)::bigint AS "Rows"
               FROM sync.batches b
               JOIN sync.agent_registry r ON r.office_id = b.office_id
              WHERE b.status = 'APPLIED'
                AND (b.applied_at AT TIME ZONE {TimeZoneId})::date BETWEEN {from} AND {to}
                AND ({scope}::text IS NULL OR r.head_office_id = {scope})
              GROUP BY 1
              ORDER BY 1
             """).ToListAsync(cancellationToken);

    public async Task<long> RowsAppliedBetweenAsync(DateTime fromUtc, DateTime toUtc, string? scope, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<long>(
            $"""
             SELECT COALESCE(SUM(b.row_count), 0)::bigint AS "Value"
               FROM sync.batches b
               JOIN sync.agent_registry r ON r.office_id = b.office_id
              WHERE b.status = 'APPLIED' AND b.applied_at >= {fromUtc} AND b.applied_at < {toUtc}
                AND ({scope}::text IS NULL OR r.head_office_id = {scope})
             """).SingleAsync(cancellationToken);

    public async Task<IReadOnlyList<OfficeRows>> TopByRowsAsync(DateOnly from, DateOnly to, int count, string? scope, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<OfficeRows>(
            $"""
             SELECT r.office_id AS "OfficeId", r.office_name AS "OfficeName", SUM(b.row_count)::bigint AS "Rows"
               FROM sync.batches b
               JOIN sync.agent_registry r ON r.office_id = b.office_id
              WHERE b.status = 'APPLIED'
                AND (b.applied_at AT TIME ZONE {TimeZoneId})::date BETWEEN {from} AND {to}
                AND ({scope}::text IS NULL OR r.head_office_id = {scope})
              GROUP BY r.office_id, r.office_name
              ORDER BY 3 DESC, 1
              LIMIT {count}
             """).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OfficeFailures>> TopByFailuresAsync(DateOnly from, DateOnly to, int count, string? scope, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<OfficeFailures>(
            $"""
             SELECT r.office_id AS "OfficeId", r.office_name AS "OfficeName",
                    SUM(d.batches_rejected + d.failed_send_slots + d.not_tallied_checks + d.day_end_failures + d.month_end_failures)::bigint AS "Total",
                    SUM(d.batches_rejected)::bigint AS "RejectedBatches",
                    SUM(d.failed_send_slots)::bigint AS "FailedSendSlots",
                    SUM(d.not_tallied_checks)::bigint AS "NotTalliedChecks",
                    SUM(d.day_end_failures)::bigint AS "DayEndFailures",
                    SUM(d.month_end_failures)::bigint AS "MonthEndFailures",
                    MAX(d.last_failure_at) AS "LastFailureAt"
               FROM dash.agent_daily_stats d
               JOIN sync.agent_registry r ON r.office_id = d.office_id
              WHERE d.business_date BETWEEN {from} AND {to}
                AND r.status = 'ACTIVE'
                AND ({scope}::text IS NULL OR r.head_office_id = {scope})
              GROUP BY r.office_id, r.office_name
             HAVING SUM(d.batches_rejected + d.failed_send_slots + d.not_tallied_checks + d.day_end_failures + d.month_end_failures) > 0
              ORDER BY 3 DESC, 9 DESC NULLS LAST
              LIMIT {count}
             """).ToListAsync(cancellationToken);
}
