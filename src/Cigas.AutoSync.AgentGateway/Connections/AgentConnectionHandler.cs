using System.Buffers;
using System.IO.Pipelines;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Features.Gateway.Connections;
using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Cigas.AutoSync.Application.Features.Gateway.Replies;
using Cigas.AutoSync.Application.Features.SyncApi.Authentication;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Connections.Features;
using Microsoft.AspNetCore.Http.Features;
using Serilog.Context;

namespace Cigas.AutoSync.AgentGateway.Connections;

/// <summary>
/// Kestrel connection handler for the agent command channel (SAD 6.9.3): mutual TLS on port 443,
/// HELLO first, then KEEPALIVE / BYE / ACK / NACK from the agent and commands from the server,
/// all as length-prefixed JSON. Asynchronous I/O, no thread per connection (SAD 6.9.7).
/// </summary>
internal sealed partial class AgentConnectionHandler(
    AgentSessionRegistry registry,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    IOptions<SyncApiConfigurations> options,
    ILogger<AgentConnectionHandler> logger) : ConnectionHandler
{
    private readonly AgentGatewaySettings _settings = options.Value.AgentGateway;

    public override async Task OnConnectedAsync(ConnectionContext connection)
    {
        string? remoteIp = (connection.RemoteEndPoint as IPEndPoint)?.Address.ToString();
        X509Certificate2? certificate = connection.Features.Get<ITlsConnectionFeature>()?.ClientCertificate;
        if (certificate is null)
        {
            LogRejected(logger, remoteIp, GatewayErrorMessages.MissingCertificate);
            return;
        }

        // Identify the office from the certificate (agent registry), never from the IP address.
        Result<AgentIdentity> identity = await QueryAsync<AuthenticateAgentQuery, AgentIdentity>(
            new AuthenticateAgentQuery(certificate.Thumbprint), connection.ConnectionClosed);
        if (identity.IsFailure || identity.Value.Status == AgentRegistryStatuses.Revoked)
        {
            LogRejected(logger, remoteIp, identity.IsFailure ? identity.Error.Code : ErrorCodes.Agent.Revoked);
            return;
        }

        string officeId = identity.Value.OfficeId;
        using IDisposable officeProperty = LogContext.PushProperty(GatewayLogProperties.OfficeId, officeId);
        PipeReader input = connection.Transport.Input;

        // HELLO must arrive within the timeout after the TLS handshake.
        HelloMessage? hello = await ReadHelloAsync(input, officeId, connection.ConnectionClosed);
        if (hello is null)
        {
            LogRejected(logger, remoteIp, GatewayErrorMessages.HelloTimeout);
            return;
        }

        DateTime connectedAt = timeProvider.GetUtcNow().UtcDateTime;
        Result<IReadOnlyList<CommandMessage>> registered = await CommandAsync<AgentHelloCommand, IReadOnlyList<CommandMessage>>(
            new AgentHelloCommand(officeId, hello, _settings.NodeName, remoteIp, connectedAt), connection.ConnectionClosed);
        if (registered.IsFailure)
        {
            LogRejected(logger, remoteIp, registered.Error.Code);
            return;
        }

        var session = new AgentSession(connection, officeId, remoteIp, connectedAt, timeProvider);
        registry.Register(session);
        LogRegistered(logger, officeId, _settings.NodeName, remoteIp);

        ByeMessage? bye = null;
        try
        {
            // PENDING items are sent as soon as the agent connects (SAD 6.9.4).
            foreach (CommandMessage pending in registered.Value)
            {
                await session.SendAsync(pending, connection.ConnectionClosed);
            }

            bye = await ReadLoopAsync(session, input, connection.ConnectionClosed);
        }
        catch (Exception ex) when (ex is ConnectionResetException or ConnectionAbortedException or OperationCanceledException or IOException)
        {
            // Connection lost: handled below as an unclean disconnect.
        }
        catch (Exception ex)
        {
            LogHandlerFailed(logger, ex, officeId);
        }
        finally
        {
            registry.Remove(session);
            string reason = bye is not null
                ? bye.Reason ?? DisconnectReasons.Exit
                : session.CloseReason ?? DisconnectReasons.ConnectionLost;
            LogClosed(logger, officeId, reason);

            await CommandAsync(new AgentDisconnectedCommand(officeId, _settings.NodeName, connectedAt, reason, bye is not null, bye?.PendingBatches),
                CancellationToken.None);
        }
    }

    private async Task<HelloMessage?> ReadHelloAsync(PipeReader input, string officeId, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_settings.HelloTimeoutSeconds));
        try
        {
            byte[]? frame = await ReadFrameAsync(input, officeId, timeout.Token);
            if (frame is null)
            {
                return null;
            }

            AgentMessageEnvelope? envelope = JsonSerializer.Deserialize<AgentMessageEnvelope>(frame, JsonDefaults.Options);
            return string.Equals(envelope?.Type, AgentMessageTypes.Hello, StringComparison.OrdinalIgnoreCase)
                ? JsonSerializer.Deserialize<HelloMessage>(frame, JsonDefaults.Options)
                : null;
        }
        catch (Exception ex) when (ex is OperationCanceledException or JsonException)
        {
            return null;
        }
    }

    private async Task<ByeMessage?> ReadLoopAsync(AgentSession session, PipeReader input, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            byte[]? frame = await ReadFrameAsync(input, session.OfficeId, cancellationToken);
            if (frame is null)
            {
                return null;
            }

            session.Touch();
            AgentMessageEnvelope? envelope;
            try
            {
                envelope = JsonSerializer.Deserialize<AgentMessageEnvelope>(frame, JsonDefaults.Options);
            }
            catch (JsonException ex)
            {
                LogProtocolError(logger, session.OfficeId, ex.Message);
                continue;
            }

            // ACK / NACK carry the commandId of the command they answer.
            if (envelope?.CommandId is not null && envelope.Status is not null)
            {
                AgentReply? reply = JsonSerializer.Deserialize<AgentReply>(frame, JsonDefaults.Options);
                if (reply is not null)
                {
                    session.CompleteReply(reply);
                    Result recorded = await CommandAsync(new RecordAgentReplyCommand(session.OfficeId, reply), cancellationToken);
                    if (recorded.IsFailure)
                    {
                        LogReplyNotRecorded(logger, reply.CommandId, session.OfficeId, recorded.Error.Code);
                    }
                }

                continue;
            }

            switch (envelope?.Type?.ToUpperInvariant())
            {
                case AgentMessageTypes.Keepalive:
                    // Answer so that NAT and proxies keep the tunnel open; last-seen is kept in memory only.
                    await session.SendAsync(new { type = AgentMessageTypes.Keepalive }, cancellationToken);
                    break;
                case AgentMessageTypes.Bye:
                    return JsonSerializer.Deserialize<ByeMessage>(frame, JsonDefaults.Options) ?? new ByeMessage();
                case AgentMessageTypes.Hello:
                    break;
                default:
                    LogUnknownMessage(logger, session.OfficeId, envelope?.Type ?? string.Empty);
                    break;
            }
        }

        return null;
    }

    /// <summary>Reads one frame, or null when the connection ends or a frame is too large (message size limit).</summary>
    private async Task<byte[]?> ReadFrameAsync(PipeReader input, string officeId, CancellationToken cancellationToken)
    {
        while (true)
        {
            ReadResult result = await input.ReadAsync(cancellationToken);
            ReadOnlySequence<byte> buffer = result.Buffer;
            MessageFraming.FrameResult frameResult = MessageFraming.TryReadFrame(ref buffer, _settings.MaxMessageBytes, out ReadOnlySequence<byte> payload);

            switch (frameResult)
            {
                case MessageFraming.FrameResult.Frame:
                    byte[] frame = payload.ToArray();
                    input.AdvanceTo(buffer.Start);
                    return frame;
                case MessageFraming.FrameResult.TooLarge:
                    LogProtocolError(logger, officeId, ErrorCodes.Gateway.MessageTooLarge);
                    input.AdvanceTo(result.Buffer.End);
                    return null;
                default:
                    input.AdvanceTo(buffer.Start, buffer.End);
                    if (result.IsCompleted || result.IsCanceled)
                    {
                        return null;
                    }

                    break;
            }
        }
    }

    private async Task<Result<TResponse>> QueryAsync<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken)
        where TQuery : IQuery<TResponse>
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>().Handle(query, cancellationToken);
    }

    private async Task<Result<TResponse>> CommandAsync<TCommand, TResponse>(TCommand command, CancellationToken cancellationToken)
        where TCommand : ICommand<TResponse>
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>().Handle(command, cancellationToken);
    }

    private async Task<Result> CommandAsync<TCommand>(TCommand command, CancellationToken cancellationToken)
        where TCommand : ICommand
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand>>().Handle(command, cancellationToken);
    }

    [LoggerMessage(EventId = 6100, Level = LogLevel.Warning, Message = GatewayLogMessages.ConnectionRejected)]
    private static partial void LogRejected(ILogger logger, string? remoteIp, string reason);

    [LoggerMessage(EventId = 6101, Level = LogLevel.Information, Message = GatewayLogMessages.AgentRegistered)]
    private static partial void LogRegistered(ILogger logger, string officeId, string gatewayNode, string? remoteIp);

    [LoggerMessage(EventId = 6102, Level = LogLevel.Information, Message = GatewayLogMessages.ConnectionClosed)]
    private static partial void LogClosed(ILogger logger, string officeId, string reason);

    [LoggerMessage(EventId = 6103, Level = LogLevel.Warning, Message = GatewayLogMessages.ProtocolError)]
    private static partial void LogProtocolError(ILogger logger, string officeId, string reason);

    [LoggerMessage(EventId = 6104, Level = LogLevel.Warning, Message = GatewayLogMessages.UnknownMessage)]
    private static partial void LogUnknownMessage(ILogger logger, string officeId, string type);

    [LoggerMessage(EventId = 6105, Level = LogLevel.Warning, Message = GatewayLogMessages.ReplyNotRecorded)]
    private static partial void LogReplyNotRecorded(ILogger logger, Guid commandId, string officeId, string reason);

    [LoggerMessage(EventId = 6106, Level = LogLevel.Error, Message = GatewayLogMessages.ConnectionHandlerFailed)]
    private static partial void LogHandlerFailed(ILogger logger, Exception exception, string officeId);
}
