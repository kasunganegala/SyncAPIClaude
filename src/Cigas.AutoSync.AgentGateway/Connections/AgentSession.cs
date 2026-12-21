using System.Collections.Concurrent;
using System.Text.Json;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Microsoft.AspNetCore.Connections;

namespace Cigas.AutoSync.AgentGateway.Connections;

/// <summary>
/// One agent's live command connection. Several commands can be outstanding at once; each is answered
/// with ACK or NACK carrying the same commandId (SAD 6.9.3).
/// </summary>
internal sealed class AgentSession(ConnectionContext connection, string officeId, string? remoteIp, DateTime connectedAtUtc, TimeProvider timeProvider)
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly ConcurrentDictionary<Guid, TaskCompletionSource<AgentReply>> _pendingReplies = new();
    private long _lastSeenTicks = timeProvider.GetUtcNow().UtcTicks;

    public string OfficeId { get; } = officeId;

    public string? RemoteIp { get; } = remoteIp;

    public DateTime ConnectedAtUtc { get; } = connectedAtUtc;

    public string ConnectionId => connection.ConnectionId;

    /// <summary>Last traffic from the agent (kept in memory only; written to the database once a minute).</summary>
    public DateTime LastSeenUtc => new(Interlocked.Read(ref _lastSeenTicks), DateTimeKind.Utc);

    /// <summary>Why the gateway closed the connection, when it did.</summary>
    public string? CloseReason { get; private set; }

    public void Touch() => Interlocked.Exchange(ref _lastSeenTicks, timeProvider.GetUtcNow().UtcTicks);

    public async Task SendAsync<T>(T message, CancellationToken cancellationToken)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(message, JsonDefaults.Options);
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await MessageFraming.WriteFrameAsync(connection.Transport.Output, body, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>Sends a command and waits for the agent's ACK/NACK, or null when it does not answer in time.</summary>
    public async Task<AgentReply?> SendCommandAsync(CommandMessage message, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var completion = _pendingReplies.GetOrAdd(message.CommandId, _ => new TaskCompletionSource<AgentReply>(TaskCreationOptions.RunContinuationsAsynchronously));
        try
        {
            await SendAsync(message, cancellationToken);
            return await completion.Task.WaitAsync(timeout, cancellationToken);
        }
        catch (TimeoutException)
        {
            return null;
        }
        finally
        {
            _pendingReplies.TryRemove(message.CommandId, out _);
        }
    }

    /// <summary>Completes a waiting <see cref="SendCommandAsync"/> call, if any.</summary>
    public void CompleteReply(AgentReply reply)
    {
        if (_pendingReplies.TryGetValue(reply.CommandId, out TaskCompletionSource<AgentReply>? completion))
        {
            completion.TrySetResult(reply);
        }
    }

    public void Close(string reason)
    {
        CloseReason ??= reason;
        connection.Abort(new ConnectionAbortedException(reason));
    }
}
