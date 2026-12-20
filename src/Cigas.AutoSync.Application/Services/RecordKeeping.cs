using System.Text.Json;
using Cigas.AutoSync.Application.Common;

namespace Cigas.AutoSync.Application.Services;

/// <summary>Adds sync log and audit entries to the current unit of work (saved with the caller's changes).</summary>
public static class RecordKeeping
{
    public static void AddSyncLog(
        this IStagingDbContext db,
        DateTime atUtc,
        string level,
        string eventName,
        string? officeId,
        string? detail,
        string? requestId = null,
        string? batchId = null,
        Guid? commandId = null)
    {
        db.SyncLogs.Add(new SyncLog
        {
            At = atUtc,
            Level = level,
            Event = eventName,
            OfficeId = officeId,
            Detail = detail,
            RequestId = requestId,
            BatchId = batchId,
            CommandId = commandId
        });
    }

    public static void AddAudit(
        this IStagingDbContext db,
        DateTime atUtc,
        string userName,
        string action,
        string targetType,
        string? targetId,
        string? officeId,
        object? oldValue,
        object? newValue,
        string? reason,
        string? result,
        IRequestContext? request)
    {
        db.AuditLogs.Add(new AuditLog
        {
            At = atUtc,
            UserName = userName,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            OfficeId = officeId,
            OldValue = oldValue is null ? null : JsonSerializer.Serialize(oldValue, JsonDefaults.Options),
            NewValue = newValue is null ? null : JsonSerializer.Serialize(newValue, JsonDefaults.Options),
            Reason = reason,
            Result = result,
            RequestId = request?.RequestId,
            SourceIp = request?.RemoteIp
        });
    }
}
