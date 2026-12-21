using Cigas.AutoSync.AgentGateway.Connections;
using Cigas.AutoSync.AgentGateway.Security;
using Cigas.AutoSync.Application.Features.Gateway.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cigas.AutoSync.AgentGateway.Endpoints;

/// <summary>
/// Internal gateway endpoints (not exposed outside the data centre, SAD 6.9.2). The Configuration Manager
/// asks this node to deliver one message to a connected agent and gets the agent's reply.
/// </summary>
public static class GatewayInternalEndpoints
{
    public static IEndpointRouteBuilder MapGatewayInternalEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup(GatewayRoutes.Internal)
            .WithTags(GatewayTags.Internal)
            .AddEndpointFilter<ServiceCallerFilter>();

        group.MapPost(GatewayRoutes.DeliverMessage, DeliverAsync);
        group.MapGet(GatewayRoutes.Connections, GetConnections);
        return app;
    }

    private static async Task<Results<Ok<DeliverMessageResponse>, NotFound<DeliverMessageResponse>, JsonHttpResult<DeliverMessageResponse>>> DeliverAsync(
        string officeId,
        DeliverMessageRequest request,
        AgentSessionRegistry registry,
        IOptions<SyncApiConfigurations> options,
        CancellationToken cancellationToken)
    {
        if (!registry.TryGet(officeId, out AgentSession? session) || session is null
            || !string.Equals(request.Message.OfficeId, officeId, StringComparison.Ordinal))
        {
            return TypedResults.NotFound(new DeliverMessageResponse(false, null, ErrorCodes.Agent.NotConnected));
        }

        int timeoutSeconds = request.TimeoutSeconds > 0 ? request.TimeoutSeconds : options.Value.ConfigManager.CommandReplyTimeoutSeconds;
        AgentReply? reply = await session.SendCommandAsync(request.Message, TimeSpan.FromSeconds(timeoutSeconds), cancellationToken);

        return reply is null
            ? TypedResults.Json(new DeliverMessageResponse(false, null, ErrorCodes.Gateway.ReplyTimeout), statusCode: StatusCodes.Status504GatewayTimeout)
            : TypedResults.Ok(new DeliverMessageResponse(true, reply, null));
    }

    private static Ok<ConnectionsResponse> GetConnections(AgentSessionRegistry registry, IOptions<SyncApiConfigurations> options) =>
        TypedResults.Ok(new ConnectionsResponse(
            options.Value.AgentGateway.NodeName,
            registry.Count,
            registry.Snapshot().Select(s => new ConnectionInfo(s.OfficeId, s.ConnectedAtUtc, s.LastSeenUtc, s.RemoteIp)).ToList()));

    public sealed record ConnectionsResponse(string GatewayNode, int Count, IReadOnlyList<ConnectionInfo> Connections);

    /// <param name="RemoteIp">Information only; never used to identify an agent.</param>
    public sealed record ConnectionInfo(string OfficeId, DateTime ConnectedAtUtc, DateTime LastSeenUtc, string? RemoteIp);
}
