using Cigas.AutoSync.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Cigas.AutoSync.Infrastructure.HealthChecks;

/// <summary>Degraded when a background job has not completed within three of its intervals.</summary>
internal sealed class BackgroundJobsHealthCheck(
    IBackgroundJobMonitor monitor,
    TimeProvider timeProvider,
    IOptions<SyncApiConfigurations> options) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        SyncApiConfigurations settings = options.Value;
        var expected = new Dictionary<string, TimeSpan>(StringComparer.Ordinal)
        {
            [BackgroundJobNames.CommandDispatcher] = TimeSpan.FromSeconds(settings.ConfigManager.DispatchIntervalSeconds * 3 + 30),
            [BackgroundJobNames.StatusRules] = TimeSpan.FromSeconds(settings.Dashboard.StatusRulesIntervalSeconds * 3 + 30)
        };

        DateTimeOffset now = timeProvider.GetUtcNow();
        var data = new Dictionary<string, object>(StringComparer.Ordinal);
        var stale = new List<string>();
        foreach ((string job, TimeSpan maxAge) in expected)
        {
            if (monitor.LastSuccess.TryGetValue(job, out DateTimeOffset last))
            {
                data[job] = last;
                if (now - last > maxAge)
                {
                    stale.Add(job);
                }
            }
            else
            {
                data[job] = HealthCheckMessages.NotRunYet;
            }
        }

        return Task.FromResult(stale.Count == 0
            ? HealthCheckResult.Healthy(HealthCheckMessages.JobsHealthy, data)
            : HealthCheckResult.Degraded(string.Format(System.Globalization.CultureInfo.InvariantCulture, HealthCheckMessages.JobsStale, string.Join(", ", stale)), data: data));
    }
}
