namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Results of the agent's tally check (SAD 6.3.4).</summary>
public static class TallyStatuses
{
    public const string Tallied = "TALLIED";
    public const string NotTallied = "NOT_TALLIED";
    public const string DayEndNotTallied = "DAY_END_NOT_TALLIED";
    public const string TallyError = "TALLY_ERROR";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Tallied, NotTallied, DayEndNotTallied, TallyError
    };
}

/// <summary>Where a tally check result was reported from.</summary>
public static class TallyCheckSources
{
    public const string Heartbeat = "HEARTBEAT";
    public const string Batch = "BATCH";
}
