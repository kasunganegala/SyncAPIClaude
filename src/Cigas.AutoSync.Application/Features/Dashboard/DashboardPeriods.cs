namespace Cigas.AutoSync.Application.Features.Dashboard;

/// <summary>Turns a statistics period into a Sri Lanka business date range.</summary>
internal static class DashboardPeriods
{
    public static (DateOnly From, DateOnly To) Resolve(string period, DateOnly today, int financialYearStartMonth)
    {
        return period.ToLowerInvariant() switch
        {
            StatPeriods.Month => (new DateOnly(today.Year, today.Month, 1), today),
            StatPeriods.FinancialYear => (FinancialYearStart(today, financialYearStartMonth), today),
            _ => (today, today)
        };
    }

    private static DateOnly FinancialYearStart(DateOnly today, int startMonth)
    {
        int month = Math.Clamp(startMonth, 1, 12);
        int year = today.Month >= month ? today.Year : today.Year - 1;
        return new DateOnly(year, month, 1);
    }
}
