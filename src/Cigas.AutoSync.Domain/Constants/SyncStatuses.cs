namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Last sync status of an office on the dashboard (SAD 6.8.1).</summary>
public static class SyncStatuses
{
    public const string Synced = "SYNCED";
    public const string Received = "RECEIVED";
    public const string NoNewData = "NO_NEW_DATA";
    public const string NotTallied = "NOT_TALLIED";
    public const string Retrying = "RETRYING";
    public const string DayEndNotTallied = "DAY_END_NOT_TALLIED";
    public const string MonthEndMissed = "MONTH_END_MISSED";
    public const string Rejected = "REJECTED";

    /// <summary>The seven pie-chart slices, in the priority order used when several rules match.</summary>
    public static readonly IReadOnlyList<string> PiePriority =
    [
        MonthEndMissed, DayEndNotTallied, Retrying, NotTallied, Received, NoNewData, Synced
    ];

    /// <summary>Statuses that count as a successful sync.</summary>
    public static readonly IReadOnlySet<string> Success = new HashSet<string>(StringComparer.Ordinal) { Synced, NoNewData };
}

/// <summary>Alert flags shown above the pie chart and used as list filters (SAD 6.8.1).</summary>
public static class AlertFlags
{
    public const string Rejected = "REJECTED";
    public const string Delayed = "DELAYED";
    public const string NotClosed = "NOT_CLOSED";
    public const string NotStarted = "NOT_STARTED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Rejected, Delayed, NotClosed, NotStarted
    };
}
