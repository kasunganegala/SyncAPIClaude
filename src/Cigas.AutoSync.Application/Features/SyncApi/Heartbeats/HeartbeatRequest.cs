using Cigas.AutoSync.Application.Features.Gateway.Contracts;

namespace Cigas.AutoSync.Application.Features.SyncApi.Heartbeats;

/// <summary>Agent status sent every hour and at sign-out (SAD 6.6.1, Appendix B.3).</summary>
public sealed record HeartbeatRequest
{
    public string? AgentVersion { get; init; }

    public int? ConfigVersion { get; init; }

    public long? LastConfirmedSequence { get; init; }

    /// <summary>Batches waiting in the agent outbox.</summary>
    public int PendingCount { get; init; }

    /// <summary>Failed send attempts of the pending batch.</summary>
    public int FailedAttempts { get; init; }

    public string? LastError { get; init; }

    /// <summary>True when sent as the last heartbeat before the agent stops (PullOnly transport).</summary>
    public bool Stopping { get; init; }

    public HeartbeatTally? Tally { get; init; }

    /// <summary>Results of commands received through the pull fallback (Appendix B.5 format).</summary>
    public IReadOnlyList<AgentReply> CommandResults { get; init; } = [];
}

public sealed record HeartbeatTally
{
    public string Status { get; init; } = string.Empty;

    public bool IsFinal { get; init; }

    public decimal? SummaryBalance { get; init; }

    public decimal? ImprestBalance { get; init; }

    public decimal? Difference { get; init; }

    public DateTimeOffset CheckedAt { get; init; }
}

/// <summary>Heartbeat / sync response (SAD Appendix B.3).</summary>
public sealed record HeartbeatResponse(
    IReadOnlyList<BatchStatusItem> BatchStatuses,
    DateTimeOffset NextSyncAt,
    int ConfigVersion,
    IReadOnlyList<CommandMessage> PendingCommands);

public sealed record BatchStatusItem(string BatchId, long Sequence, string Status, string? Reason);
