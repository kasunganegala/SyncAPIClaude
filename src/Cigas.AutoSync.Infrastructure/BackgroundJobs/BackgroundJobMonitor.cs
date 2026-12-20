using System.Collections.Concurrent;

namespace Cigas.AutoSync.Infrastructure.BackgroundJobs;

/// <summary>Remembers when each background job last ran successfully (read by the health check).</summary>
public interface IBackgroundJobMonitor
{
    void MarkSuccess(string jobName);

    IReadOnlyDictionary<string, DateTimeOffset> LastSuccess { get; }
}

internal sealed class BackgroundJobMonitor(TimeProvider timeProvider) : IBackgroundJobMonitor
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastSuccess = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, DateTimeOffset> LastSuccess => _lastSuccess;

    public void MarkSuccess(string jobName) => _lastSuccess[jobName] = timeProvider.GetUtcNow();
}
