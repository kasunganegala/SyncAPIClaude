namespace Cigas.AutoSync.Infrastructure.Time;

/// <summary>Sri Jayawardenepura / Sri Lanka time (Asia/Colombo, UTC+05:30) on top of <see cref="TimeProvider"/>.</summary>
internal sealed class SriLankaClock : ISriLankaClock
{
    private readonly TimeProvider _timeProvider;

    public SriLankaClock(TimeProvider timeProvider, IOptions<SyncApiConfigurations> options)
    {
        _timeProvider = timeProvider;
        TimeZoneSettings settings = options.Value.TimeZone;
        TimeZone = FindTimeZone(settings.Id, settings.WindowsId);
    }

    public TimeZoneInfo TimeZone { get; }

    public DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), TimeZone);

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);

    public DateTimeOffset ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTime(new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)), TimeZone);

    public DateTimeOffset? ToLocal(DateTime? utc) => utc is null ? null : ToLocal(utc.Value);

    public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(ToLocal(utc).DateTime);

    public DateTime ToUtc(DateOnly date, TimeOnly time) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified), TimeZone);

    private static TimeZoneInfo FindTimeZone(string ianaId, string windowsId)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(ianaId, out TimeZoneInfo? zone)
            || TimeZoneInfo.TryFindSystemTimeZoneById(windowsId, out zone))
        {
            return zone;
        }

        throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            ErrorMessages.General.MissingTimeZone, ianaId, windowsId));
    }
}
