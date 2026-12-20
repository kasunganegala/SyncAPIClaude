using System.Globalization;

namespace Cigas.AutoSync.Application.Services;

/// <summary>Working days and hours in Sri Lanka time (used by the agent status rules, SAD 6.8.2).</summary>
public interface IWorkingHours
{
    bool IsWorkingDay(DateOnly date);

    bool IsWorkingTime(DateTimeOffset nowLocal);

    TimeOnly NotStartedFlagTime { get; }

    TimeOnly MonthEndViewFromTime { get; }
}

internal sealed class WorkingHours(IOptions<SyncApiConfigurations> options) : IWorkingHours
{
    private readonly DashboardSettings _settings = options.Value.Dashboard;

    public TimeOnly NotStartedFlagTime => Parse(_settings.NotStartedFlagTime);

    public TimeOnly MonthEndViewFromTime => Parse(_settings.MonthEndViewFromTime);

    public bool IsWorkingDay(DateOnly date) => _settings.WorkingDays.Contains(date.DayOfWeek);

    public bool IsWorkingTime(DateTimeOffset nowLocal)
    {
        var date = DateOnly.FromDateTime(nowLocal.DateTime);
        var time = TimeOnly.FromDateTime(nowLocal.DateTime);
        return IsWorkingDay(date) && time >= Parse(_settings.WorkingDayStartTime) && time < Parse(_settings.WorkingDayEndTime);
    }

    private static TimeOnly Parse(string value) => TimeOnly.ParseExact(value, TimeFormats.HourMinute, CultureInfo.InvariantCulture);
}
