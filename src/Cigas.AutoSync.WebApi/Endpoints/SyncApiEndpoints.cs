using System.Globalization;
using Cigas.AutoSync.Application.Features.SyncApi.AgentConfiguration;
using Cigas.AutoSync.Application.Features.SyncApi.Batches;
using Cigas.AutoSync.Application.Features.SyncApi.Enrolment;
using Cigas.AutoSync.Application.Features.SyncApi.Heartbeats;

namespace Cigas.AutoSync.WebApi.Endpoints;

/// <summary>
/// Sync API endpoints (SAD 6.6.1). Agents authenticate with their client certificate; every endpoint uses the
/// same request guard (rate limit per office, request timeout).
/// </summary>
public static class SyncApiEndpoints
{
    /// <summary>Route templates. The URL carries the API version (SAD 6.6.3).</summary>
    private static class Routes
    {
        public const string Base = "/api/v1";
        public const string Batches = "/batches";
        public const string BatchById = "/batches/{batchId}";
        public const string Heartbeat = "/heartbeat";
        public const string Config = "/config";
        public const string Enrol = "/enrol";
        public const string BatchLocation = Base + "/batches/{0}";
    }

    public static IEndpointRouteBuilder MapSyncApiEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup(Routes.Base).WithTags(EndpointTags.SyncApi);

        RouteGroupBuilder agent = group.MapGroup(string.Empty)
            .RequireAuthorization(PolicyNames.ActiveAgent)
            .RequireRateLimiting(RateLimitPolicies.PerOffice);
        agent.WithRequestTimeout(RequestTimeoutPolicies.SyncApi);

        agent.MapPost(Routes.Batches, SubmitBatchAsync)
            .WithName(EndpointNames.SubmitBatch)
            .WithSummary(EndpointSummaries.SubmitBatch)
            .Accepts<BatchPayload>(ContentTypes.Json)
            .Produces<BatchReceipt>(StatusCodes.Status201Created)
            .Produces<BatchReceipt>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        agent.MapPost(Routes.Heartbeat, RecordHeartbeatAsync)
            .WithName(EndpointNames.Heartbeat)
            .WithSummary(EndpointSummaries.Heartbeat)
            .Produces<HeartbeatResponse>()
            .ProducesValidationProblem();

        agent.MapGet(Routes.BatchById, GetBatchStatusAsync)
            .WithName(EndpointNames.GetBatch)
            .WithSummary(EndpointSummaries.GetBatch)
            .Produces<BatchStatusResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        agent.MapGet(Routes.Config, GetConfigAsync)
            .WithName(EndpointNames.GetAgentConfig)
            .WithSummary(EndpointSummaries.GetAgentConfig)
            .Produces<AgentConfigResponse>();

        group.MapPost(Routes.Enrol, EnrolAsync)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Enrolment)
            .WithName(EndpointNames.Enrol)
            .WithSummary(EndpointSummaries.Enrol)
            .Produces<EnrolAgentResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<Results<Created<BatchReceipt>, Ok<BatchReceipt>, ProblemHttpResult>> SubmitBatchAsync(
        HttpContext http,
        ICommandHandler<SubmitBatchCommand, SubmitBatchResult> handler,
        IOptions<SyncApiConfigurations> options,
        CancellationToken cancellationToken)
    {
        long limit = options.Value.SyncApi.MaxPayloadBytes;
        Result<byte[]> body = await RequestBodyReader.ReadAsync(http, limit, cancellationToken);
        if (body.IsFailure)
        {
            return body.Error.ToProblem();
        }

        bool gzip = string.Equals(http.Request.Headers[HeaderNames.ContentEncoding], HeaderNames.Gzip, StringComparison.OrdinalIgnoreCase);
        Result<SubmitBatchResult> result = await handler.Handle(
            new SubmitBatchCommand(http.User.AgentOfficeId(), body.Value, gzip), cancellationToken);

        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        BatchReceipt receipt = result.Value.Receipt;
        return result.Value.IsDuplicate
            ? TypedResults.Ok(receipt)
            : TypedResults.Created(string.Format(CultureInfo.InvariantCulture, Routes.BatchLocation, Uri.EscapeDataString(receipt.BatchId)), receipt);
    }

    private static async Task<Results<Ok<HeartbeatResponse>, ProblemHttpResult>> RecordHeartbeatAsync(
        HttpContext http,
        HeartbeatRequest request,
        ICommandHandler<RecordHeartbeatCommand, HeartbeatResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<HeartbeatResponse> result = await handler.Handle(new RecordHeartbeatCommand(http.User.AgentOfficeId(), request), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<BatchStatusResponse>, ProblemHttpResult>> GetBatchStatusAsync(
        HttpContext http,
        string batchId,
        IQueryHandler<GetBatchStatusQuery, BatchStatusResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<BatchStatusResponse> result = await handler.Handle(new GetBatchStatusQuery(http.User.AgentOfficeId(), batchId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<AgentConfigResponse>, ProblemHttpResult>> GetConfigAsync(
        HttpContext http,
        IQueryHandler<GetAgentConfigQuery, AgentConfigResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<AgentConfigResponse> result = await handler.Handle(new GetAgentConfigQuery(http.User.AgentOfficeId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Created<EnrolAgentResponse>, ProblemHttpResult>> EnrolAsync(
        EnrolRequest request,
        ICommandHandler<EnrolAgentCommand, EnrolAgentResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<EnrolAgentResponse> result = await handler.Handle(
            new EnrolAgentCommand(request.OfficeId, request.EnrolmentCode, request.AgentVersion), cancellationToken);
        return result.IsSuccess ? TypedResults.Created((string?)null, result.Value) : result.ToProblem();
    }

    /// <summary>Body of POST /api/v1/enrol.</summary>
    public sealed record EnrolRequest(string OfficeId, string EnrolmentCode, string? AgentVersion);
}
