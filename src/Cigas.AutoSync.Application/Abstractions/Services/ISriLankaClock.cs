namespace Cigas.AutoSync.Application.Abstractions.Services;

/// <summary>
/// Clock for the Sri Lanka time zone (Asia/Colombo, UTC+05:30). All business dates,
/// sync slots and cut-off times are in this time zone; the database stores UTC.
/// </summary>
public interface ISriLankaClock
{
    TimeZoneInfo TimeZone { get; }

    /// <summary>Current UTC time (kind Utc), for timestamptz columns.</summary>
    DateTime UtcNow { get; }

    /// <summary>Current Sri Lanka local time with its +05:30 offset.</summary>
    DateTimeOffset Now { get; }

    /// <summary>Today's business date in Sri Lanka.</summary>
    DateOnly Today { get; }

    DateTimeOffset ToLocal(DateTime utc);

    DateTimeOffset? ToLocal(DateTime? utc);

    DateOnly ToBusinessDate(DateTime utc);

    /// <summary>Converts a Sri Lanka local date and time to UTC.</summary>
    DateTime ToUtc(DateOnly date, TimeOnly time);
}
