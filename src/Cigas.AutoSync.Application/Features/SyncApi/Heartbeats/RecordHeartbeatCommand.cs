namespace Cigas.AutoSync.Application.Features.SyncApi.Heartbeats;

/// <summary>POST /api/v1/heartbeat.</summary>
public sealed record RecordHeartbeatCommand(string OfficeId, HeartbeatRequest Request) : ICommand<HeartbeatResponse>;
