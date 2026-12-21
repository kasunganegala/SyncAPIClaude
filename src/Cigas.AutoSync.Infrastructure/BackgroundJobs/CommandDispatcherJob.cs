using Cigas.AutoSync.Application.Services;
using Cigas.AutoSync.Infrastructure.Logging;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Cigas.AutoSync.Infrastructure.BackgroundJobs;

/// <summary>
/// Command dispatcher (SAD 6.9.1): sends PENDING commands to connected agents through their gateway
/// node and expires overdue commands.
/// </summary>
internal sealed class CommandDispatcherJob(
    NpgsqlDataSource dataSource,
    IServiceScopeFactory scopeFactory,
    IBackgroundJobMonitor monitor,
    IOptions<SyncApiConfigurations> options,
    ILogger<CommandDispatcherJob> logger)
    : SingletonPeriodicJob(dataSource, scopeFactory, monitor, logger)
{
    protected override string JobName => BackgroundJobNames.CommandDispatcher;

    protected override long LockKey => AdvisoryLockKeys.CommandDispatcher;

    protected override TimeSpan Interval => TimeSpan.FromSeconds(options.Value.ConfigManager.DispatchIntervalSeconds);

    protected override async Task RunOnceAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        ICommandQueue queue = services.GetRequiredService<ICommandQueue>();
        await queue.ExpireOverdueAsync(cancellationToken);
        int dispatched = await queue.DispatchPendingAsync(cancellationToken);
        if (dispatched > 0)
        {
            InfrastructureLog.DispatchedCommands(logger, dispatched);
        }
    }
}
