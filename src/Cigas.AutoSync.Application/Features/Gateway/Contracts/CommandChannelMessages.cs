using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cigas.AutoSync.Application.Features.Gateway.Contracts;

/// <summary>Command sent from the server to an agent (SAD Appendix B.4).</summary>
public sealed record CommandMessage
{
    public required Guid CommandId { get; init; }

    public required string Type { get; init; }

    public required string OfficeId { get; init; }

    public required DateTimeOffset IssuedAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public JsonElement? Payload { get; init; }
}

/// <summary>Agent reply to a command (SAD Appendix B.5).</summary>
public sealed record AgentReply
{
    public required Guid CommandId { get; init; }

    /// <summary>ACK or NACK.</summary>
    public required string Status { get; init; }

    public string? Reason { get; init; }

    public string? AgentVersion { get; init; }

    public long? LastConfirmedSequence { get; init; }

    public DateTimeOffset? ProcessedAt { get; init; }

    [JsonIgnore]
    public bool IsAck => string.Equals(Status, AgentMessageTypes.Ack, StringComparison.OrdinalIgnoreCase);
}

/// <summary>First message from the agent after connecting.</summary>
public sealed record HelloMessage
{
    public string Type { get; init; } = AgentMessageTypes.Hello;

    public required string OfficeId { get; init; }

    public string? AgentVersion { get; init; }

    public int? ConfigVersion { get; init; }

    public int PendingBatches { get; init; }
}

/// <summary>Clean stop notice from the agent.</summary>
public sealed record ByeMessage
{
    public string Type { get; init; } = AgentMessageTypes.Bye;

    public string? Reason { get; init; }

    public int PendingBatches { get; init; }
}

/// <summary>Envelope used by the gateway to read the type of an incoming message.</summary>
public sealed record AgentMessageEnvelope
{
    public string? Type { get; init; }

    public Guid? CommandId { get; init; }

    public string? Status { get; init; }
}

/// <summary>Body of POST /internal/agents/{id}/messages on the gateway.</summary>
public sealed record DeliverMessageRequest(CommandMessage Message, int TimeoutSeconds);

/// <summary>Response of POST /internal/agents/{id}/messages.</summary>
public sealed record DeliverMessageResponse(bool Delivered, AgentReply? Reply, string? Error);
