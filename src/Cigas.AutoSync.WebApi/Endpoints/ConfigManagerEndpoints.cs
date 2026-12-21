using System.Text.Json;
using Cigas.AutoSync.Application.Features.ConfigManager.Commands;
using Cigas.AutoSync.Application.Features.ConfigManager.Configuration;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.WebApi.Endpoints;

/// <summary>
/// Configuration Manager API endpoints (SAD 6.9.2), used by the dashboard with the user's session, role and office scope.
/// The gateway's internal endpoint (POST /internal/agents/{id}/messages) is in the Agent Gateway host.
/// </summary>
public static class ConfigManagerEndpoints
{
    /// <summary>Route templates. The URL carries the API version (SAD 6.6.3).</summary>
    private static class Routes
    {
        public const string Base = "/api/v1";
        public const string GlobalConfig = "/config/global";
        public const string OfficeConfig = "/config/offices/{officeId}";
        public const string AgentCommands = "/agents/{officeId}/commands";
        public const string Broadcast = "/commands/broadcast";
        public const string CommandById = "/commands/{commandId:guid}";
        public const string Ping = "/agents/{officeId}/ping";
    }

    public static IEndpointRouteBuilder MapConfigManagerEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup(Routes.Base)
            .WithTags(EndpointTags.ConfigManager)
            .RequireAuthorization(PolicyNames.DashboardActor);

        group.MapGet(Routes.GlobalConfig, GetGlobalAsync)
            .WithName(EndpointNames.GetGlobalConfig).WithSummary(EndpointSummaries.GetGlobalConfig)
            .Produces<GlobalConfigResponse>().ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut(Routes.GlobalConfig, UpdateGlobalAsync)
            .RequireAuthorization(PolicyNames.Administrator)
            .WithName(EndpointNames.UpdateGlobalConfig).WithSummary(EndpointSummaries.UpdateGlobalConfig)
            .Produces<ConfigChangeResult>().ProducesValidationProblem();

        group.MapGet(Routes.OfficeConfig, GetOfficeAsync)
            .WithName(EndpointNames.GetOfficeConfig).WithSummary(EndpointSummaries.GetOfficeConfig)
            .Produces<OfficeConfigResponse>().ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut(Routes.OfficeConfig, SetOfficeOverrideAsync)
            .RequireAuthorization(PolicyNames.Administrator)
            .WithName(EndpointNames.SetOfficeOverride).WithSummary(EndpointSummaries.SetOfficeOverride)
            .Produces<ConfigChangeResult>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost(Routes.AgentCommands, SendCommandAsync)
            .WithName(EndpointNames.SendAgentCommand).WithSummary(EndpointSummaries.SendAgentCommand)
            .Produces<CommandQueuedResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem().ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost(Routes.Broadcast, BroadcastAsync)
            .RequireAuthorization(PolicyNames.Administrator)
            .WithName(EndpointNames.BroadcastCommand).WithSummary(EndpointSummaries.BroadcastCommand)
            .Produces<BroadcastQueuedResponse>(StatusCodes.Status202Accepted).ProducesValidationProblem();

        group.MapGet(Routes.CommandById, GetCommandAsync)
            .WithName(EndpointNames.GetCommand).WithSummary(EndpointSummaries.GetCommand)
            .Produces<CommandStatusResponse>().ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost(Routes.Ping, PingAsync)
            .WithName(EndpointNames.PingAgent).WithSummary(EndpointSummaries.PingAgent)
            .Produces<PingResponse>().ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    /// <summary>
    /// GET /api/v1/config/global: reads the current global Sync Agent settings (sync times, slot window, cut-off times, intervals, Sync API URL, minimum agent version).
    /// Returns 200 with the settings, their version and who changed them last, or 404 if no configuration exists yet.
    /// </summary>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<GlobalConfigResponse>, ProblemHttpResult>> GetGlobalAsync(
        IQueryHandler<GetGlobalConfigQuery, GlobalConfigResponse> handler, CancellationToken cancellationToken)
    {
        Result<GlobalConfigResponse> result = await handler.Handle(new GetGlobalConfigQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// PUT /api/v1/config/global (administrators): saves a new version of the global settings and queues a CONFIG_PUSH command for every active agent.
    /// Returns 200 with the new version and the number of CONFIG_PUSH commands queued, or 400 if a setting is invalid.
    /// </summary>
    /// <param name="request">Body: <c>settings</c> is the full set of global settings; <c>reason</c> is a free-text reason kept in the audit log.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<ConfigChangeResult>, ProblemHttpResult>> UpdateGlobalAsync(
        UpdateGlobalConfigRequest request,
        ICommandHandler<UpdateGlobalConfigCommand, ConfigChangeResult> handler,
        CancellationToken cancellationToken)
    {
        Result<ConfigChangeResult> result = await handler.Handle(new UpdateGlobalConfigCommand(request.Settings, request.Reason), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/config/offices/{officeId}: reads the settings one office actually uses, the global settings with that office's override applied.
    /// Returns 200 with the effective settings and where each value comes from (global or override), or 404 if the office is unknown or outside the user's scope.
    /// </summary>
    /// <param name="officeId">Office ID of the agent, for example SO-COL-011.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<OfficeConfigResponse>, ProblemHttpResult>> GetOfficeAsync(
        string officeId, IQueryHandler<GetOfficeConfigQuery, OfficeConfigResponse> handler, CancellationToken cancellationToken)
    {
        Result<OfficeConfigResponse> result = await handler.Handle(new GetOfficeConfigQuery(officeId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// PUT /api/v1/config/offices/{officeId} (administrators): sets or clears an office's override and queues a CONFIG_PUSH command for that agent.
    /// Returns 200 with the new version, 400 if a setting is invalid, or 404 if the office is unknown.
    /// </summary>
    /// <param name="officeId">Office ID of the agent whose override changes.</param>
    /// <param name="request">Body: <c>settings</c> holds only the overridden settings by name (null or empty clears the override); <c>reason</c> is kept in the audit log.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<ConfigChangeResult>, ProblemHttpResult>> SetOfficeOverrideAsync(
        string officeId,
        SetOfficeOverrideRequest request,
        ICommandHandler<SetOfficeOverrideCommand, ConfigChangeResult> handler,
        CancellationToken cancellationToken)
    {
        Result<ConfigChangeResult> result = await handler.Handle(new SetOfficeOverrideCommand(officeId, request.Settings, request.Reason), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// POST /api/v1/agents/{officeId}/commands: queues one command (CONFIG_PUSH, SYNC_NOW, RESYNC, UPDATE_AGENT or PING) for one agent; the dispatcher delivers it through the Agent Gateway.
    /// Returns 202 with the command ID and its status, 400 if the request is invalid, 403 if the office is outside the user's scope, or 404 if it is unknown.
    /// </summary>
    /// <param name="officeId">Office ID of the target agent.</param>
    /// <param name="request">Body: <c>type</c> is the command type; <c>reason</c> is kept in the audit log; <c>mode</c> is the SYNC_NOW mode (RETRY or FORCE); <c>agentVersion</c>, <c>downloadUrl</c> and <c>fileHash</c> describe the package for UPDATE_AGENT.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Accepted<CommandQueuedResponse>, ProblemHttpResult>> SendCommandAsync(
        string officeId,
        SendCommandRequest request,
        ICommandHandler<SendAgentCommandCommand, CommandQueuedResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<CommandQueuedResponse> result = await handler.Handle(
            new SendAgentCommandCommand(officeId, request.Type?.ToUpperInvariant() ?? string.Empty, request.ToOptions(), request.Reason), cancellationToken);
        return result.IsSuccess ? TypedResults.Accepted((string?)null, result.Value) : result.ToProblem();
    }

    /// <summary>
    /// POST /api/v1/commands/broadcast (administrators): queues the same command for every active agent, or only for one head office and its sub offices.
    /// Returns 202 with the broadcast ID and how many commands were queued, or 400 if the request is invalid.
    /// </summary>
    /// <param name="request">Body: <c>type</c> is the command type; <c>headOfficeId</c> limits the broadcast to one head office group (null means all agents); <c>reason</c>, <c>mode</c>, <c>agentVersion</c>, <c>downloadUrl</c> and <c>fileHash</c> are as for a single command.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Accepted<BroadcastQueuedResponse>, ProblemHttpResult>> BroadcastAsync(
        BroadcastRequest request,
        ICommandHandler<BroadcastCommandCommand, BroadcastQueuedResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<BroadcastQueuedResponse> result = await handler.Handle(
            new BroadcastCommandCommand(request.Type?.ToUpperInvariant() ?? string.Empty, request.HeadOfficeId, request.ToOptions(), request.Reason),
            cancellationToken);
        return result.IsSuccess ? TypedResults.Accepted((string?)null, result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/commands/{commandId}: reads the delivery status of a command (PENDING, SENT, ACKED, FAILED or EXPIRED).
    /// Returns 200 with the status, attempts, timestamps and the agent's reply, or 404 if the command is unknown or outside the user's scope.
    /// </summary>
    /// <param name="commandId">ID of the command, as returned when it was queued.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<CommandStatusResponse>, ProblemHttpResult>> GetCommandAsync(
        Guid commandId, IQueryHandler<GetCommandStatusQuery, CommandStatusResponse> handler, CancellationToken cancellationToken)
    {
        Result<CommandStatusResponse> result = await handler.Handle(new GetCommandStatusQuery(commandId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// POST /api/v1/agents/{officeId}/ping: sends a PING to one agent and waits up to 10 seconds for its reply.
    /// Returns 200 saying whether the agent responded, with its version, last confirmed batch sequence and connection details, or 404 if the office is unknown.
    /// </summary>
    /// <param name="officeId">Office ID of the agent to ping.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<PingResponse>, ProblemHttpResult>> PingAsync(
        string officeId, ICommandHandler<PingAgentCommand, PingResponse> handler, CancellationToken cancellationToken)
    {
        Result<PingResponse> result = await handler.Handle(new PingAgentCommand(officeId, null), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    public sealed record UpdateGlobalConfigRequest(GlobalConfigSettings Settings, string? Reason);

    /// <param name="Settings">Overridden settings by name (syncTimes, slotWindowSeconds, cutOffTime, ..., transport); null or empty clears the override.</param>
    public sealed record SetOfficeOverrideRequest(Dictionary<string, JsonElement>? Settings, string? Reason);

    public sealed record SendCommandRequest(string? Type, string? Reason, string? Mode, string? AgentVersion, string? DownloadUrl, string? FileHash)
    {
        public CommandOptions ToOptions() => new() { Mode = Mode, AgentVersion = AgentVersion, DownloadUrl = DownloadUrl, FileHash = FileHash };
    }

    public sealed record BroadcastRequest(string? Type, string? HeadOfficeId, string? Reason, string? Mode, string? AgentVersion, string? DownloadUrl, string? FileHash)
    {
        public CommandOptions ToOptions() => new() { Mode = Mode, AgentVersion = AgentVersion, DownloadUrl = DownloadUrl, FileHash = FileHash };
    }
}
