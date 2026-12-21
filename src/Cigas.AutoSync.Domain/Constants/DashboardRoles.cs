namespace Cigas.AutoSync.Domain.Constants;

/// <summary>Dashboard roles (SAD 6.11).</summary>
public static class DashboardRoles
{
    public const string Administrator = "ADMINISTRATOR";
    public const string OperationsOfficer = "OPERATIONS_OFFICER";
    public const string HeadOfficeUser = "HEAD_OFFICE_USER";
    public const string TreasuryViewer = "TREASURY_VIEWER";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Administrator, OperationsOfficer, HeadOfficeUser, TreasuryViewer
    };
}

/// <summary>Row actions on the dashboard agent list (SAD 6.8.4).</summary>
public static class DashboardActions
{
    public const string Retry = "RETRY";
    public const string Check = "CHECK";
    public const string ForceSync = "FORCE_SYNC";
    public const string CheckStatus = "CHECK_STATUS";
    public const string ReconfigPush = "RECONFIG_PUSH";

    /// <summary>Actions that can be posted (CHECK only reads the staging DB).</summary>
    public static readonly IReadOnlySet<string> Postable = new HashSet<string>(StringComparer.Ordinal)
    {
        Retry, ForceSync, CheckStatus, ReconfigPush
    };
}

/// <summary>Statistic periods (SAD 6.8.5).</summary>
public static class StatPeriods
{
    public const string Today = "today";
    public const string Month = "month";
    public const string FinancialYear = "year";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Today, Month, FinancialYear };
}

/// <summary>Top-N metrics (SAD 6.8.5).</summary>
public static class StatMetrics
{
    public const string Rows = "rows";
    public const string Failures = "failures";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Rows, Failures };
}
