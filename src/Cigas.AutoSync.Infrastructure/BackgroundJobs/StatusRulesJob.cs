using Cigas.AutoSync.Application.Abstractions.Messaging;
using Cigas.AutoSync.Application.Features.Dashboard.StatusRules;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Cigas.AutoSync.Infrastructure.BackgroundJobs;

/// <summary>The one-minute job that applies the time-based dashboard status rules (SAD 6.8.6).</summary>
internal sealed class StatusRulesJob(
    NpgsqlDataSource dataSource,
    IServiceScopeFactory scopeFactory,
    IBackgroundJobMonitor monitor,
    IOptions<SyncApiConfigurations> options,
    ILogger<StatusRulesJob> logger)
    : SingletonPeriodicJob(dataSource, scopeFactory, monitor, logger)
{
    protected override string JobName => BackgroundJobNames.StatusRules;

    protected override long LockKey => AdvisoryLockKeys.StatusRules;

    protected override TimeSpan Interval => TimeSpan.FromSeconds(options.Value.Dashboard.StatusRulesIntervalSeconds);

    protected override async Task RunOnceAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var handler = services.GetRequiredService<ICommandHandler<ApplyStatusRulesCommand, int>>();
        await handler.Handle(new ApplyStatusRulesCommand(), cancellationToken);
    }
}
