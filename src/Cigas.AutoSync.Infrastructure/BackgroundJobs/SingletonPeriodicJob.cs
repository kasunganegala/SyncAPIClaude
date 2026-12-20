using Cigas.AutoSync.Infrastructure.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Cigas.AutoSync.Infrastructure.BackgroundJobs;

/// <summary>
/// Runs work on a fixed interval in a new DI scope. A PostgreSQL advisory lock makes sure only one
/// Web API instance runs the job at a time (the API runs as two or more instances, SAD 6.6).
/// </summary>
internal abstract class SingletonPeriodicJob(
    NpgsqlDataSource dataSource,
    IServiceScopeFactory scopeFactory,
    IBackgroundJobMonitor monitor,
    ILogger logger) : BackgroundService
{
    protected abstract string JobName { get; }

    protected abstract long LockKey { get; }

    protected abstract TimeSpan Interval { get; }

    protected abstract Task RunOnceAsync(IServiceProvider services, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        InfrastructureLog.JobStarted(logger, JobName);
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await RunWithLockAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                InfrastructureLog.JobFailed(logger, ex, JobName);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunWithLockAsync(CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
        if (!await ExecuteLockAsync(connection, SqlStatements.TryAdvisoryLock, cancellationToken))
        {
            InfrastructureLog.JobSkippedLock(logger, JobName);
            monitor.MarkSuccess(JobName);
            return;
        }

        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            await RunOnceAsync(scope.ServiceProvider, cancellationToken);
            monitor.MarkSuccess(JobName);
        }
        finally
        {
            await ExecuteLockAsync(connection, SqlStatements.AdvisoryUnlock, CancellationToken.None);
        }
    }

    private async Task<bool> ExecuteLockAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using NpgsqlCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue(SqlParameters.Key, LockKey);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
