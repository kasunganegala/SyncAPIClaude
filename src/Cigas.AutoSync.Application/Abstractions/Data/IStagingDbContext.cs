using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Cigas.AutoSync.Application.Abstractions.Data;

/// <summary>
/// The staging DB as seen by the Application layer. Implemented by the scaffolded
/// StagingDbContext in Infrastructure (database first: no migrations).
/// </summary>
public interface IStagingDbContext
{
    DbSet<AgentConfig> AgentConfigs { get; }

    DbSet<AgentConfigOverride> AgentConfigOverrides { get; }

    DbSet<AgentConnection> AgentConnections { get; }

    DbSet<AgentDailyStat> AgentDailyStats { get; }

    DbSet<AgentRegistry> AgentRegistries { get; }

    DbSet<AgentStatusCurrent> AgentStatusCurrents { get; }

    DbSet<AuditLog> AuditLogs { get; }

    DbSet<Batch> Batches { get; }

    DbSet<BatchRow> BatchRows { get; }

    DbSet<BatchVoucher> BatchVouchers { get; }

    DbSet<Command> Commands { get; }

    DbSet<DashboardUser> DashboardUsers { get; }

    DbSet<EnrolmentCode> EnrolmentCodes { get; }

    DbSet<Heartbeat> Heartbeats { get; }

    DbSet<SyncLog> SyncLogs { get; }

    DbSet<TallyCheck> TallyChecks { get; }


    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Next configuration version: the highest version in cfg.agent_config or cfg.agent_config_override plus one.
    /// Call it inside a serializable transaction so that two concurrent changes cannot take the same version.
    /// </summary>
    Task<int> NextConfigVersionAsync(CancellationToken cancellationToken);

    /// <summary>True when the exception is a unique-key violation in PostgreSQL.</summary>
    bool IsUniqueViolation(DbUpdateException exception, out string? constraintName);

    /// <summary>Discards tracked changes after a failed SaveChanges.</summary>
    void ClearChangeTracker();
}
