namespace Cigas.AutoSync.Application.Features.ConfigManager.Commands;

/// <summary>Delivery status of a command (PENDING, SENT, ACKED, FAILED, EXPIRED).</summary>
public sealed record CommandStatusResponse(
    Guid CommandId,
    string OfficeId,
    string Type,
    string Status,
    int Attempts,
    string RequestedBy,
    DateTimeOffset RequestedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? SentAt,
    DateTimeOffset? CompletedAt,
    string? Result,
    string? Reason,
    Guid? BroadcastId);

public sealed record CommandQueuedResponse(Guid CommandId, string OfficeId, string Type, string Status);

public sealed record BroadcastQueuedResponse(Guid BroadcastId, string Type, int CommandsQueued);

public sealed record PingResponse(
    string OfficeId,
    bool Responded,
    string AgentStatus,
    Guid CommandId,
    string? AgentVersion,
    long? LastConfirmedSequence,
    DateTimeOffset? ConnectedSince,
    LatestHeartbeat? LatestHeartbeat,
    string? Error);

public sealed record LatestHeartbeat(
    DateTimeOffset ReceivedAt,
    string? AgentVersion,
    int PendingCount,
    string? LastError,
    string? TallyStatus,
    DateTimeOffset? TallyCheckedAt);
