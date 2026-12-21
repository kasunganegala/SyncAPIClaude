namespace Cigas.AutoSync.Infrastructure.Persistence;

/// <summary>
/// Dashboard statistics with EF Core LINQ. Batch times are stored in UTC; they are converted to the
/// Sri Lanka business date in the database: Npgsql translates TimeZoneInfo.ConvertTimeBySystemTimeZoneId
/// on a timestamptz column to AT TIME ZONE, so the grouping runs in PostgreSQL.
/// </summary>
internal sealed class StatisticsReader(StagingDbContext db, IOptions<SyncApiConfigurations> options) : IStatisticsReader
{
    private string TimeZoneId => options.Value.TimeZone.Id;

    public async Task<IReadOnlyList<DailyRows>> RowsAppliedPerDayAsync(DateOnly from, DateOnly to, string? scope, CancellationToken cancellationToken)
    {
        string timeZone = TimeZoneId;
        return await (
                from b in AppliedBatches(scope)
                let businessDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(b.AppliedAt!.Value, timeZone))
                where businessDate >= @from && businessDate <= to
                group b by businessDate into day
                orderby day.Key
                select new DailyRows(day.Key, day.Sum(b => (long)b.RowCount)))
            .ToListAsync(cancellationToken);
    }

    public async Task<long> RowsAppliedBetweenAsync(DateTime fromUtc, DateTime toUtc, string? scope, CancellationToken cancellationToken) =>
        await AppliedBatches(scope)
            .Where(b => b.AppliedAt >= fromUtc && b.AppliedAt < toUtc)
            .SumAsync(b => (long)b.RowCount, cancellationToken);

    public async Task<IReadOnlyList<OfficeRows>> TopByRowsAsync(DateOnly from, DateOnly to, int count, string? scope, CancellationToken cancellationToken)
    {
        string timeZone = TimeZoneId;
        return await (
                from b in AppliedBatches(scope)
                let businessDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(b.AppliedAt!.Value, timeZone))
                where businessDate >= @from && businessDate <= to
                group b by new { b.OfficeId, b.Office.OfficeName } into office
                select new { office.Key.OfficeId, office.Key.OfficeName, Rows = office.Sum(b => (long)b.RowCount) })
            .OrderByDescending(o => o.Rows)
            .ThenBy(o => o.OfficeId)
            .Take(count)
            .Select(o => new OfficeRows(o.OfficeId, o.OfficeName, o.Rows))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OfficeFailures>> TopByFailuresAsync(DateOnly from, DateOnly to, int count, string? scope, CancellationToken cancellationToken) =>
        await (
                from d in db.AgentDailyStats
                where d.BusinessDate >= @from && d.BusinessDate <= to
                      && d.Office.Status == AgentRegistryStatuses.Active
                      && (scope == null || d.Office.HeadOfficeId == scope)
                group d by new { d.OfficeId, d.Office.OfficeName } into office
                select new
                {
                    office.Key.OfficeId,
                    office.Key.OfficeName,
                    Total = office.Sum(d => (long)d.BatchesRejected + d.FailedSendSlots + d.NotTalliedChecks + d.DayEndFailures + d.MonthEndFailures),
                    RejectedBatches = office.Sum(d => (long)d.BatchesRejected),
                    FailedSendSlots = office.Sum(d => (long)d.FailedSendSlots),
                    NotTalliedChecks = office.Sum(d => (long)d.NotTalliedChecks),
                    DayEndFailures = office.Sum(d => (long)d.DayEndFailures),
                    MonthEndFailures = office.Sum(d => (long)d.MonthEndFailures),
                    LastFailureAt = office.Max(d => d.LastFailureAt)
                })
            .Where(o => o.Total > 0)
            .OrderByDescending(o => o.Total)
            .ThenByDescending(o => o.LastFailureAt != null)
            .ThenByDescending(o => o.LastFailureAt)
            .Take(count)
            .Select(o => new OfficeFailures(o.OfficeId, o.OfficeName, o.Total, o.RejectedBatches, o.FailedSendSlots,
                o.NotTalliedChecks, o.DayEndFailures, o.MonthEndFailures, o.LastFailureAt))
            .ToListAsync(cancellationToken);

    /// <summary>Batches applied to Central DB, limited to one head office when a scope is given.</summary>
    private IQueryable<Batch> AppliedBatches(string? scope) =>
        db.Batches.AsNoTracking()
            .Where(b => b.Status == BatchStatuses.Applied && b.AppliedAt != null
                        && (scope == null || b.Office.HeadOfficeId == scope));
}
