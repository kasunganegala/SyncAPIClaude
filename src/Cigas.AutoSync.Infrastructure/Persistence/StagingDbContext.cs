using System;
using System.Collections.Generic;
using Cigas.AutoSync.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cigas.AutoSync.Infrastructure.Persistence;

public partial class StagingDbContext : DbContext
{
    public StagingDbContext(DbContextOptions<StagingDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AgentConfig> AgentConfigs { get; set; }

    public virtual DbSet<AgentConfigOverride> AgentConfigOverrides { get; set; }

    public virtual DbSet<AgentConnection> AgentConnections { get; set; }

    public virtual DbSet<AgentDailyStat> AgentDailyStats { get; set; }

    public virtual DbSet<AgentRegistry> AgentRegistries { get; set; }

    public virtual DbSet<AgentStatusCurrent> AgentStatusCurrents { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<Batch> Batches { get; set; }

    public virtual DbSet<BatchRow> BatchRows { get; set; }

    public virtual DbSet<BatchVoucher> BatchVouchers { get; set; }

    public virtual DbSet<Command> Commands { get; set; }

    public virtual DbSet<DashboardUser> DashboardUsers { get; set; }

    public virtual DbSet<EnrolmentCode> EnrolmentCodes { get; set; }

    public virtual DbSet<Heartbeat> Heartbeats { get; set; }

    public virtual DbSet<SyncLog> SyncLogs { get; set; }

    public virtual DbSet<TallyCheck> TallyChecks { get; set; }

    public virtual DbSet<VAgentOverview> VAgentOverviews { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AgentConfig>(entity =>
        {
            entity.HasKey(e => e.Version).HasName("pk_agent_config");

            entity.ToTable("agent_config", "cfg");

            entity.Property(e => e.Version)
                .HasDefaultValueSql("nextval('cfg.config_version_seq'::regclass)")
                .HasColumnName("version");
            entity.Property(e => e.ChangeReason)
                .HasMaxLength(500)
                .HasColumnName("change_reason");
            entity.Property(e => e.ChangedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("changed_at");
            entity.Property(e => e.ChangedBy)
                .HasMaxLength(100)
                .HasColumnName("changed_by");
            entity.Property(e => e.CutOffTime).HasColumnName("cut_off_time");
            entity.Property(e => e.HeartbeatMinutes)
                .HasDefaultValue(60)
                .HasColumnName("heartbeat_minutes");
            entity.Property(e => e.JitterSeconds).HasColumnName("jitter_seconds");
            entity.Property(e => e.KeepaliveSeconds)
                .HasDefaultValue(30)
                .HasColumnName("keepalive_seconds");
            entity.Property(e => e.MinAgentVersion)
                .HasMaxLength(20)
                .HasColumnName("min_agent_version");
            entity.Property(e => e.MonthEndCutOffTime).HasColumnName("month_end_cut_off_time");
            entity.Property(e => e.SlotWindowSeconds).HasColumnName("slot_window_seconds");
            entity.Property(e => e.SyncApiUrl)
                .HasMaxLength(300)
                .HasColumnName("sync_api_url");
            entity.Property(e => e.SyncTimes).HasColumnName("sync_times");
        });

        modelBuilder.Entity<AgentConfigOverride>(entity =>
        {
            entity.HasKey(e => e.OfficeId).HasName("pk_agent_config_override");

            entity.ToTable("agent_config_override", "cfg");

            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.ChangeReason)
                .HasMaxLength(500)
                .HasColumnName("change_reason");
            entity.Property(e => e.ChangedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("changed_at");
            entity.Property(e => e.ChangedBy)
                .HasMaxLength(100)
                .HasColumnName("changed_by");
            entity.Property(e => e.SettingsJson)
                .HasColumnType("jsonb")
                .HasColumnName("settings_json");
            entity.Property(e => e.Version)
                .HasDefaultValueSql("nextval('cfg.config_version_seq'::regclass)")
                .HasColumnName("version");

            entity.HasOne(d => d.Office).WithOne(p => p.AgentConfigOverride)
                .HasForeignKey<AgentConfigOverride>(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_agent_config_override_agent_registry");
        });

        modelBuilder.Entity<AgentConnection>(entity =>
        {
            entity.HasKey(e => e.OfficeId).HasName("pk_agent_connection");

            entity.ToTable("agent_connection", "cfg");

            entity.HasIndex(e => e.GatewayNode, "ix_agent_connection_gateway_node");

            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.AgentVersion)
                .HasMaxLength(20)
                .HasColumnName("agent_version");
            entity.Property(e => e.ConfigVersion).HasColumnName("config_version");
            entity.Property(e => e.ConnectedAt).HasColumnName("connected_at");
            entity.Property(e => e.GatewayNode)
                .HasMaxLength(100)
                .HasColumnName("gateway_node");
            entity.Property(e => e.LastSeenAt).HasColumnName("last_seen_at");
            entity.Property(e => e.RemoteIp)
                .HasMaxLength(45)
                .HasColumnName("remote_ip");

            entity.HasOne(d => d.Office).WithOne(p => p.AgentConnection)
                .HasForeignKey<AgentConnection>(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_agent_connection_agent_registry");
        });

        modelBuilder.Entity<AgentDailyStat>(entity =>
        {
            entity.HasKey(e => new { e.OfficeId, e.BusinessDate }).HasName("pk_agent_daily_stats");

            entity.ToTable("agent_daily_stats", "dash");

            entity.HasIndex(e => e.BusinessDate, "ix_agent_daily_stats_business_date");

            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.BusinessDate).HasColumnName("business_date");
            entity.Property(e => e.BatchesApplied).HasColumnName("batches_applied");
            entity.Property(e => e.BatchesReceived).HasColumnName("batches_received");
            entity.Property(e => e.BatchesRejected).HasColumnName("batches_rejected");
            entity.Property(e => e.DayClosed).HasColumnName("day_closed");
            entity.Property(e => e.DayEndFailures).HasColumnName("day_end_failures");
            entity.Property(e => e.FailedSendSlots).HasColumnName("failed_send_slots");
            entity.Property(e => e.LastFailureAt).HasColumnName("last_failure_at");
            entity.Property(e => e.MonthEndFailures).HasColumnName("month_end_failures");
            entity.Property(e => e.NotTalliedChecks).HasColumnName("not_tallied_checks");
            entity.Property(e => e.RowsApplied).HasColumnName("rows_applied");
            entity.Property(e => e.RowsReceived).HasColumnName("rows_received");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Office).WithMany(p => p.AgentDailyStats)
                .HasForeignKey(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_agent_daily_stats_agent_registry");
        });

        modelBuilder.Entity<AgentRegistry>(entity =>
        {
            entity.HasKey(e => e.OfficeId).HasName("pk_agent_registry");

            entity.ToTable("agent_registry", "sync");

            entity.HasIndex(e => e.HeadOfficeId, "ix_agent_registry_head_office_id");

            entity.HasIndex(e => e.CertThumbprint, "uq_agent_registry_cert_thumbprint").IsUnique();

            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.AgentVersion)
                .HasMaxLength(20)
                .HasColumnName("agent_version");
            entity.Property(e => e.CertExpiresAt).HasColumnName("cert_expires_at");
            entity.Property(e => e.CertSerialNumber)
                .HasMaxLength(64)
                .HasColumnName("cert_serial_number");
            entity.Property(e => e.CertThumbprint)
                .HasMaxLength(64)
                .HasColumnName("cert_thumbprint");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.EnrolledAt).HasColumnName("enrolled_at");
            entity.Property(e => e.HeadOfficeId)
                .HasMaxLength(20)
                .HasColumnName("head_office_id");
            entity.Property(e => e.LastConnectedAt).HasColumnName("last_connected_at");
            entity.Property(e => e.LastDisconnectReason)
                .HasMaxLength(50)
                .HasColumnName("last_disconnect_reason");
            entity.Property(e => e.LastRemoteIp)
                .HasMaxLength(45)
                .HasColumnName("last_remote_ip");
            entity.Property(e => e.LastSeenAt).HasColumnName("last_seen_at");
            entity.Property(e => e.Location)
                .HasMaxLength(150)
                .HasColumnName("location");
            entity.Property(e => e.OfficeName)
                .HasMaxLength(150)
                .HasColumnName("office_name");
            entity.Property(e => e.OfficeType)
                .HasMaxLength(10)
                .HasColumnName("office_type");
            entity.Property(e => e.RevokedAt).HasColumnName("revoked_at");
            entity.Property(e => e.RevokedBy)
                .HasMaxLength(100)
                .HasColumnName("revoked_by");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValueSql("'ACTIVE'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.Transport)
                .HasMaxLength(10)
                .HasDefaultValueSql("'SOCKET'::character varying")
                .HasColumnName("transport");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<AgentStatusCurrent>(entity =>
        {
            entity.HasKey(e => e.OfficeId).HasName("pk_agent_status_current");

            entity.ToTable("agent_status_current", "dash");

            entity.HasIndex(e => e.AgentStatus, "ix_agent_status_current_agent_status");

            entity.HasIndex(e => e.LastSyncStatus, "ix_agent_status_current_last_sync_status");

            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.AgentStatus)
                .HasMaxLength(20)
                .HasDefaultValueSql("'UNKNOWN'::character varying")
                .HasColumnName("agent_status");
            entity.Property(e => e.AgentStatusAt).HasColumnName("agent_status_at");
            entity.Property(e => e.AgentVersion)
                .HasMaxLength(20)
                .HasColumnName("agent_version");
            entity.Property(e => e.ConfigVersion).HasColumnName("config_version");
            entity.Property(e => e.ConnectedSince).HasColumnName("connected_since");
            entity.Property(e => e.DayClosedDate).HasColumnName("day_closed_date");
            entity.Property(e => e.Difference)
                .HasPrecision(18, 2)
                .HasColumnName("difference");
            entity.Property(e => e.FailedAttempts).HasColumnName("failed_attempts");
            entity.Property(e => e.FlagDelayed).HasColumnName("flag_delayed");
            entity.Property(e => e.FlagMonthEndMissed).HasColumnName("flag_month_end_missed");
            entity.Property(e => e.FlagNotClosed).HasColumnName("flag_not_closed");
            entity.Property(e => e.FlagNotStarted).HasColumnName("flag_not_started");
            entity.Property(e => e.FlagRejected).HasColumnName("flag_rejected");
            entity.Property(e => e.ImprestBalance)
                .HasPrecision(18, 2)
                .HasColumnName("imprest_balance");
            entity.Property(e => e.LastBatchAppliedAt).HasColumnName("last_batch_applied_at");
            entity.Property(e => e.LastBatchId)
                .HasMaxLength(50)
                .HasColumnName("last_batch_id");
            entity.Property(e => e.LastBatchReceivedAt).HasColumnName("last_batch_received_at");
            entity.Property(e => e.LastBatchStatus)
                .HasMaxLength(15)
                .HasColumnName("last_batch_status");
            entity.Property(e => e.LastContactAt).HasColumnName("last_contact_at");
            entity.Property(e => e.LastError).HasColumnName("last_error");
            entity.Property(e => e.LastHeartbeatAt).HasColumnName("last_heartbeat_at");
            entity.Property(e => e.LastSyncAt).HasColumnName("last_sync_at");
            entity.Property(e => e.LastSyncStatus)
                .HasMaxLength(30)
                .HasColumnName("last_sync_status");
            entity.Property(e => e.LastTalliedAt).HasColumnName("last_tallied_at");
            entity.Property(e => e.LatestTallyCheckedAt).HasColumnName("latest_tally_checked_at");
            entity.Property(e => e.LatestTallyIsDayEnd).HasColumnName("latest_tally_is_day_end");
            entity.Property(e => e.LatestTallyStatus)
                .HasMaxLength(30)
                .HasColumnName("latest_tally_status");
            entity.Property(e => e.PendingCommandId).HasColumnName("pending_command_id");
            entity.Property(e => e.PendingCommandType)
                .HasMaxLength(20)
                .HasColumnName("pending_command_type");
            entity.Property(e => e.PendingCount).HasColumnName("pending_count");
            entity.Property(e => e.SummaryBalance)
                .HasPrecision(18, 2)
                .HasColumnName("summary_balance");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Office).WithOne(p => p.AgentStatusCurrent)
                .HasForeignKey<AgentStatusCurrent>(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_agent_status_current_agent_registry");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.AuditLogId).HasName("pk_audit_log");

            entity.ToTable("audit_log", "audit");

            entity.HasIndex(e => e.At, "ix_audit_log_at").IsDescending();

            entity.HasIndex(e => e.OfficeId, "ix_audit_log_office_id");

            entity.Property(e => e.AuditLogId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("audit_log_id");
            entity.Property(e => e.Action)
                .HasMaxLength(50)
                .HasColumnName("action");
            entity.Property(e => e.At)
                .HasDefaultValueSql("now()")
                .HasColumnName("at");
            entity.Property(e => e.NewValue)
                .HasColumnType("jsonb")
                .HasColumnName("new_value");
            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.OldValue)
                .HasColumnType("jsonb")
                .HasColumnName("old_value");
            entity.Property(e => e.Reason)
                .HasMaxLength(500)
                .HasColumnName("reason");
            entity.Property(e => e.RequestId)
                .HasMaxLength(64)
                .HasColumnName("request_id");
            entity.Property(e => e.Result)
                .HasMaxLength(50)
                .HasColumnName("result");
            entity.Property(e => e.SourceIp)
                .HasMaxLength(45)
                .HasColumnName("source_ip");
            entity.Property(e => e.TargetId)
                .HasMaxLength(100)
                .HasColumnName("target_id");
            entity.Property(e => e.TargetType)
                .HasMaxLength(30)
                .HasColumnName("target_type");
            entity.Property(e => e.UserName)
                .HasMaxLength(100)
                .HasColumnName("user_name");
        });

        modelBuilder.Entity<Batch>(entity =>
        {
            entity.HasKey(e => e.BatchId).HasName("pk_batches");

            entity.ToTable("batches", "sync");

            entity.HasIndex(e => e.AppliedAt, "ix_batches_applied_at").HasFilter("((status)::text = 'APPLIED'::text)");

            entity.HasIndex(e => new { e.OfficeId, e.ReceivedAt }, "ix_batches_office_id_received_at").IsDescending(false, true);

            entity.HasIndex(e => new { e.Status, e.ReceivedAt }, "ix_batches_status_received_at");

            entity.HasIndex(e => new { e.OfficeId, e.Sequence }, "uq_batches_office_id_sequence").IsUnique();

            entity.Property(e => e.BatchId)
                .HasMaxLength(50)
                .HasColumnName("batch_id");
            entity.Property(e => e.AgentVersion)
                .HasMaxLength(20)
                .HasColumnName("agent_version");
            entity.Property(e => e.AppliedAt).HasColumnName("applied_at");
            entity.Property(e => e.ChangedCount).HasColumnName("changed_count");
            entity.Property(e => e.ContentHash)
                .HasMaxLength(80)
                .HasColumnName("content_hash");
            entity.Property(e => e.ExtractedAt).HasColumnName("extracted_at");
            entity.Property(e => e.FinYear).HasColumnName("fin_year");
            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.PayloadGz).HasColumnName("payload_gz");
            entity.Property(e => e.ReceivedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("received_at");
            entity.Property(e => e.RejectReason).HasColumnName("reject_reason");
            entity.Property(e => e.RequestId)
                .HasMaxLength(64)
                .HasColumnName("request_id");
            entity.Property(e => e.RowCount).HasColumnName("row_count");
            entity.Property(e => e.SchemaVersion)
                .HasMaxLength(10)
                .HasColumnName("schema_version");
            entity.Property(e => e.Sequence).HasColumnName("sequence");
            entity.Property(e => e.Status)
                .HasMaxLength(15)
                .HasDefaultValueSql("'ACCEPTED'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.SumCash)
                .HasPrecision(18, 2)
                .HasColumnName("sum_cash");
            entity.Property(e => e.SumTotal)
                .HasPrecision(18, 2)
                .HasColumnName("sum_total");
            entity.Property(e => e.TallyStatus)
                .HasMaxLength(30)
                .HasColumnName("tally_status");
            entity.Property(e => e.VoucherCount).HasColumnName("voucher_count");

            entity.HasOne(d => d.Office).WithMany(p => p.Batches)
                .HasForeignKey(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_batches_agent_registry");
        });

        modelBuilder.Entity<BatchRow>(entity =>
        {
            entity.HasKey(e => new { e.BatchId, e.VovPiv, e.LineNo }).HasName("pk_batch_rows");

            entity.ToTable("batch_rows", "sync");

            entity.Property(e => e.BatchId)
                .HasMaxLength(50)
                .HasColumnName("batch_id");
            entity.Property(e => e.VovPiv)
                .HasMaxLength(20)
                .HasColumnName("vov_piv");
            entity.Property(e => e.LineNo).HasColumnName("line_no");
            entity.Property(e => e.AccCode)
                .HasMaxLength(100)
                .HasColumnName("acc_code");
            entity.Property(e => e.BankCode)
                .HasMaxLength(20)
                .HasColumnName("bank_code");
            entity.Property(e => e.Cash)
                .HasPrecision(18, 2)
                .HasColumnName("cash");
            entity.Property(e => e.ChequeNo)
                .HasMaxLength(20)
                .HasColumnName("cheque_no");
            entity.Property(e => e.Date).HasColumnName("date");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .HasColumnName("description");
            entity.Property(e => e.ImpNo)
                .HasMaxLength(20)
                .HasColumnName("imp_no");
            entity.Property(e => e.ImpType)
                .HasMaxLength(5)
                .HasColumnName("imp_type");
            entity.Property(e => e.Month).HasColumnName("month");
            entity.Property(e => e.Realaized)
                .HasMaxLength(2)
                .HasColumnName("realaized");
            entity.Property(e => e.Receipt)
                .HasMaxLength(20)
                .HasColumnName("receipt");
            entity.Property(e => e.RelDate).HasColumnName("rel_date");
            entity.Property(e => e.Rp)
                .HasMaxLength(2)
                .HasColumnName("rp");
            entity.Property(e => e.Slips)
                .HasMaxLength(20)
                .HasColumnName("slips");
            entity.Property(e => e.Total)
                .HasPrecision(18, 2)
                .HasColumnName("total");
            entity.Property(e => e.Type)
                .HasMaxLength(5)
                .HasColumnName("type");
            entity.Property(e => e.Whom)
                .HasMaxLength(100)
                .HasColumnName("whom");

            entity.HasOne(d => d.BatchVoucher).WithMany(p => p.BatchRows)
                .HasForeignKey(d => new { d.BatchId, d.VovPiv })
                .HasConstraintName("fk_batch_rows_batch_vouchers");
        });

        modelBuilder.Entity<BatchVoucher>(entity =>
        {
            entity.HasKey(e => new { e.BatchId, e.VovPiv }).HasName("pk_batch_vouchers");

            entity.ToTable("batch_vouchers", "sync");

            entity.Property(e => e.BatchId)
                .HasMaxLength(50)
                .HasColumnName("batch_id");
            entity.Property(e => e.VovPiv)
                .HasMaxLength(20)
                .HasColumnName("vov_piv");
            entity.Property(e => e.Hash)
                .HasMaxLength(80)
                .HasColumnName("hash");
            entity.Property(e => e.LineCount).HasColumnName("line_count");
            entity.Property(e => e.Op)
                .HasMaxLength(6)
                .HasColumnName("op");
            entity.Property(e => e.Total)
                .HasPrecision(18, 2)
                .HasColumnName("total");

            entity.HasOne(d => d.Batch).WithMany(p => p.BatchVouchers)
                .HasForeignKey(d => d.BatchId)
                .HasConstraintName("fk_batch_vouchers_batches");
        });

        modelBuilder.Entity<Command>(entity =>
        {
            entity.HasKey(e => e.CommandId).HasName("pk_commands");

            entity.ToTable("commands", "cfg");

            entity.HasIndex(e => e.BroadcastId, "ix_commands_broadcast_id");

            entity.HasIndex(e => new { e.OfficeId, e.Status }, "ix_commands_office_id_status");

            entity.HasIndex(e => new { e.Status, e.ExpiresAt }, "ix_commands_status_expires_at");

            entity.Property(e => e.CommandId)
                .ValueGeneratedNever()
                .HasColumnName("command_id");
            entity.Property(e => e.Attempts).HasColumnName("attempts");
            entity.Property(e => e.BroadcastId).HasColumnName("broadcast_id");
            entity.Property(e => e.CompletedAt).HasColumnName("completed_at");
            entity.Property(e => e.ExpiresAt).HasColumnName("expires_at");
            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.PayloadJson)
                .HasColumnType("jsonb")
                .HasColumnName("payload_json");
            entity.Property(e => e.Reason)
                .HasMaxLength(500)
                .HasColumnName("reason");
            entity.Property(e => e.RequestedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("requested_at");
            entity.Property(e => e.RequestedBy)
                .HasMaxLength(100)
                .HasColumnName("requested_by");
            entity.Property(e => e.Result).HasColumnName("result");
            entity.Property(e => e.SentAt).HasColumnName("sent_at");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValueSql("'PENDING'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.Type)
                .HasMaxLength(20)
                .HasColumnName("type");

            entity.HasOne(d => d.Office).WithMany(p => p.Commands)
                .HasForeignKey(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_commands_agent_registry");
        });

        modelBuilder.Entity<DashboardUser>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("pk_dashboard_users");

            entity.ToTable("dashboard_users", "dash");

            entity.Property(e => e.UserId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("user_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.DisplayName)
                .HasMaxLength(150)
                .HasColumnName("display_name");
            entity.Property(e => e.FailedLoginCount).HasColumnName("failed_login_count");
            entity.Property(e => e.HeadOfficeId)
                .HasMaxLength(20)
                .HasColumnName("head_office_id");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.LastLoginAt).HasColumnName("last_login_at");
            entity.Property(e => e.LockoutEndAt).HasColumnName("lockout_end_at");
            entity.Property(e => e.PasswordChangedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("password_changed_at");
            entity.Property(e => e.PasswordHash).HasColumnName("password_hash");
            entity.Property(e => e.Role)
                .HasMaxLength(30)
                .HasColumnName("role");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserName)
                .HasMaxLength(100)
                .HasColumnName("user_name");
        });

        modelBuilder.Entity<EnrolmentCode>(entity =>
        {
            entity.HasKey(e => e.EnrolmentCodeId).HasName("pk_enrolment_codes");

            entity.ToTable("enrolment_codes", "sync");

            entity.HasIndex(e => e.CodeHash, "uq_enrolment_codes_code_hash").IsUnique();

            entity.Property(e => e.EnrolmentCodeId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("enrolment_code_id");
            entity.Property(e => e.CodeHash)
                .HasMaxLength(64)
                .HasColumnName("code_hash");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy)
                .HasMaxLength(100)
                .HasColumnName("created_by");
            entity.Property(e => e.ExpiresAt).HasColumnName("expires_at");
            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.UsedAt).HasColumnName("used_at");
            entity.Property(e => e.UsedFromIp)
                .HasMaxLength(45)
                .HasColumnName("used_from_ip");

            entity.HasOne(d => d.Office).WithMany(p => p.EnrolmentCodes)
                .HasForeignKey(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_enrolment_codes_agent_registry");
        });

        modelBuilder.Entity<Heartbeat>(entity =>
        {
            entity.HasKey(e => e.HeartbeatId).HasName("pk_heartbeats");

            entity.ToTable("heartbeats", "sync");

            entity.HasIndex(e => new { e.OfficeId, e.ReceivedAt }, "ix_heartbeats_office_id_received_at").IsDescending(false, true);

            entity.Property(e => e.HeartbeatId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("heartbeat_id");
            entity.Property(e => e.AgentVersion)
                .HasMaxLength(20)
                .HasColumnName("agent_version");
            entity.Property(e => e.ConfigVersion).HasColumnName("config_version");
            entity.Property(e => e.Difference)
                .HasPrecision(18, 2)
                .HasColumnName("difference");
            entity.Property(e => e.FailedAttempts).HasColumnName("failed_attempts");
            entity.Property(e => e.ImprestBalance)
                .HasPrecision(18, 2)
                .HasColumnName("imprest_balance");
            entity.Property(e => e.LastConfirmedSequence).HasColumnName("last_confirmed_sequence");
            entity.Property(e => e.LastError).HasColumnName("last_error");
            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.PendingCount).HasColumnName("pending_count");
            entity.Property(e => e.ReceivedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("received_at");
            entity.Property(e => e.RequestId)
                .HasMaxLength(64)
                .HasColumnName("request_id");
            entity.Property(e => e.Stopping).HasColumnName("stopping");
            entity.Property(e => e.SummaryBalance)
                .HasPrecision(18, 2)
                .HasColumnName("summary_balance");
            entity.Property(e => e.TallyCheckedAt).HasColumnName("tally_checked_at");
            entity.Property(e => e.TallyIsFinal).HasColumnName("tally_is_final");
            entity.Property(e => e.TallyStatus)
                .HasMaxLength(30)
                .HasColumnName("tally_status");

            entity.HasOne(d => d.Office).WithMany(p => p.Heartbeats)
                .HasForeignKey(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_heartbeats_agent_registry");
        });

        modelBuilder.Entity<SyncLog>(entity =>
        {
            entity.HasKey(e => e.SyncLogId).HasName("pk_sync_log");

            entity.ToTable("sync_log", "sync");

            entity.HasIndex(e => e.BatchId, "ix_sync_log_batch_id");

            entity.HasIndex(e => new { e.OfficeId, e.At }, "ix_sync_log_office_id_at").IsDescending(false, true);

            entity.Property(e => e.SyncLogId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("sync_log_id");
            entity.Property(e => e.At)
                .HasDefaultValueSql("now()")
                .HasColumnName("at");
            entity.Property(e => e.BatchId)
                .HasMaxLength(50)
                .HasColumnName("batch_id");
            entity.Property(e => e.CommandId).HasColumnName("command_id");
            entity.Property(e => e.Detail).HasColumnName("detail");
            entity.Property(e => e.Event)
                .HasMaxLength(50)
                .HasColumnName("event");
            entity.Property(e => e.Level)
                .HasMaxLength(10)
                .HasColumnName("level");
            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.RequestId)
                .HasMaxLength(64)
                .HasColumnName("request_id");
        });

        modelBuilder.Entity<TallyCheck>(entity =>
        {
            entity.HasKey(e => e.TallyCheckId).HasName("pk_tally_checks");

            entity.ToTable("tally_checks", "sync");

            entity.HasIndex(e => new { e.OfficeId, e.CheckedAt }, "uq_tally_checks_office_id_checked_at").IsUnique();

            entity.Property(e => e.TallyCheckId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("tally_check_id");
            entity.Property(e => e.CheckedAt).HasColumnName("checked_at");
            entity.Property(e => e.Difference)
                .HasPrecision(18, 2)
                .HasColumnName("difference");
            entity.Property(e => e.ImprestBalance)
                .HasPrecision(18, 2)
                .HasColumnName("imprest_balance");
            entity.Property(e => e.IsDayEnd).HasColumnName("is_day_end");
            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.ReceivedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("received_at");
            entity.Property(e => e.Source)
                .HasMaxLength(10)
                .HasColumnName("source");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasColumnName("status");
            entity.Property(e => e.SummaryBalance)
                .HasPrecision(18, 2)
                .HasColumnName("summary_balance");

            entity.HasOne(d => d.Office).WithMany(p => p.TallyChecks)
                .HasForeignKey(d => d.OfficeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_tally_checks_agent_registry");
        });

        modelBuilder.Entity<VAgentOverview>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("v_agent_overview", "dash");

            entity.Property(e => e.AgentStatus)
                .HasMaxLength(20)
                .HasColumnName("agent_status");
            entity.Property(e => e.AgentStatusAt).HasColumnName("agent_status_at");
            entity.Property(e => e.AgentVersion)
                .HasMaxLength(20)
                .HasColumnName("agent_version");
            entity.Property(e => e.ConfigVersion).HasColumnName("config_version");
            entity.Property(e => e.ConnectedSince).HasColumnName("connected_since");
            entity.Property(e => e.DayClosedDate).HasColumnName("day_closed_date");
            entity.Property(e => e.Difference)
                .HasPrecision(18, 2)
                .HasColumnName("difference");
            entity.Property(e => e.FlagDelayed).HasColumnName("flag_delayed");
            entity.Property(e => e.FlagMonthEndMissed).HasColumnName("flag_month_end_missed");
            entity.Property(e => e.FlagNotClosed).HasColumnName("flag_not_closed");
            entity.Property(e => e.FlagNotStarted).HasColumnName("flag_not_started");
            entity.Property(e => e.FlagRejected).HasColumnName("flag_rejected");
            entity.Property(e => e.HeadOfficeId)
                .HasMaxLength(20)
                .HasColumnName("head_office_id");
            entity.Property(e => e.ImprestBalance)
                .HasPrecision(18, 2)
                .HasColumnName("imprest_balance");
            entity.Property(e => e.LastBatchId)
                .HasMaxLength(50)
                .HasColumnName("last_batch_id");
            entity.Property(e => e.LastBatchStatus)
                .HasMaxLength(15)
                .HasColumnName("last_batch_status");
            entity.Property(e => e.LastError).HasColumnName("last_error");
            entity.Property(e => e.LastHeartbeatAt).HasColumnName("last_heartbeat_at");
            entity.Property(e => e.LastSyncAt).HasColumnName("last_sync_at");
            entity.Property(e => e.LastSyncStatus)
                .HasMaxLength(30)
                .HasColumnName("last_sync_status");
            entity.Property(e => e.LastTalliedAt).HasColumnName("last_tallied_at");
            entity.Property(e => e.LatestTallyCheckedAt).HasColumnName("latest_tally_checked_at");
            entity.Property(e => e.LatestTallyStatus)
                .HasMaxLength(30)
                .HasColumnName("latest_tally_status");
            entity.Property(e => e.Location)
                .HasMaxLength(150)
                .HasColumnName("location");
            entity.Property(e => e.OfficeId)
                .HasMaxLength(20)
                .HasColumnName("office_id");
            entity.Property(e => e.OfficeName)
                .HasMaxLength(150)
                .HasColumnName("office_name");
            entity.Property(e => e.OfficeType)
                .HasMaxLength(10)
                .HasColumnName("office_type");
            entity.Property(e => e.PendingCommandId).HasColumnName("pending_command_id");
            entity.Property(e => e.PendingCommandType)
                .HasMaxLength(20)
                .HasColumnName("pending_command_type");
            entity.Property(e => e.PendingCount).HasColumnName("pending_count");
            entity.Property(e => e.RegistryStatus)
                .HasMaxLength(10)
                .HasColumnName("registry_status");
            entity.Property(e => e.SummaryBalance)
                .HasPrecision(18, 2)
                .HasColumnName("summary_balance");
            entity.Property(e => e.Transport)
                .HasMaxLength(10)
                .HasColumnName("transport");
        });
        modelBuilder.HasSequence<int>("config_version_seq", "cfg");

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
