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

    private static async Task<Results<Ok<GlobalConfigResponse>, ProblemHttpResult>> GetGlobalAsync(
        IQueryHandler<GetGlobalConfigQuery, GlobalConfigResponse> handler, CancellationToken cancellationToken)
    {
        Result<GlobalConfigResponse> result = await handler.Handle(new GetGlobalConfigQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<ConfigChangeResult>, ProblemHttpResult>> UpdateGlobalAsync(
        UpdateGlobalConfigRequest request,
        ICommandHandler<UpdateGlobalConfigCommand, ConfigChangeResult> handler,
        CancellationToken cancellationToken)
    {
        Result<ConfigChangeResult> result = await handler.Handle(new UpdateGlobalConfigCommand(request.Settings, request.Reason), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<OfficeConfigResponse>, ProblemHttpResult>> GetOfficeAsync(
        string officeId, IQueryHandler<GetOfficeConfigQuery, OfficeConfigResponse> handler, CancellationToken cancellationToken)
    {
        Result<OfficeConfigResponse> result = await handler.Handle(new GetOfficeConfigQuery(officeId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<ConfigChangeResult>, ProblemHttpResult>> SetOfficeOverrideAsync(
        string officeId,
        SetOfficeOverrideRequest request,
        ICommandHandler<SetOfficeOverrideCommand, ConfigChangeResult> handler,
        CancellationToken cancellationToken)
    {
        Result<ConfigChangeResult> result = await handler.Handle(new SetOfficeOverrideCommand(officeId, request.Settings, request.Reason), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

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

    private static async Task<Results<Ok<CommandStatusResponse>, ProblemHttpResult>> GetCommandAsync(
        Guid commandId, IQueryHandler<GetCommandStatusQuery, CommandStatusResponse> handler, CancellationToken cancellationToken)
    {
        Result<CommandStatusResponse> result = await handler.Handle(new GetCommandStatusQuery(commandId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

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
