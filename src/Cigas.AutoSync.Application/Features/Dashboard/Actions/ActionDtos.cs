using Cigas.AutoSync.Application.Features.ConfigManager.Commands;

namespace Cigas.AutoSync.Application.Features.Dashboard.Actions;

/// <param name="Ping">Live result for CHECK_STATUS (synchronous PING).</param>
public sealed record AgentActionResponse(string OfficeId, string Action, Guid CommandId, string CommandType, string Status, PingResponse? Ping);

public sealed record BulkActionResponse(string Action, IReadOnlyList<BulkAccepted> Accepted, IReadOnlyList<BulkSkipped> Skipped);

public sealed record BulkAccepted(string OfficeId, Guid CommandId);

public sealed record BulkSkipped(string OfficeId, string Reason);
