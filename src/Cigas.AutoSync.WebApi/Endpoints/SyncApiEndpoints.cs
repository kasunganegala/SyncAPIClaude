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

        // Agent certificate: receives a batch, checks its control totals and content hash, and stores it. Body: the
        // batch JSON (gzip when Content-Encoding is gzip); the office comes from the certificate. Returns 201 with a
        // receipt, 200 with the original receipt for a duplicate, or a problem if rejected.
        agent.MapPost(Routes.Batches, SubmitBatchAsync)
            .WithName(EndpointNames.SubmitBatch)
            .WithSummary(EndpointSummaries.SubmitBatch)
            .WithDescription(EndpointDescriptions.SubmitBatch)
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

        // Agent certificate: records the agent's status. Body: versions, last confirmed sequence, pending count, failed
        // attempts, last error, stopping flag and latest tally result. Returns 200 with recent batch statuses, next sync
        // time, config version and pending commands.
        agent.MapPost(Routes.Heartbeat, RecordHeartbeatAsync)
            .WithName(EndpointNames.Heartbeat)
            .WithSummary(EndpointSummaries.Heartbeat)
            .WithDescription(EndpointDescriptions.Heartbeat)
            .Produces<HeartbeatResponse>()
            .ProducesValidationProblem();

        // Agent certificate: reads one batch of the calling office. Route: batchId is the batch ID the agent sent.
        // Returns 200 with the status and receipt, or 404 if unknown or another office's batch.
        agent.MapGet(Routes.BatchById, GetBatchStatusAsync)
            .WithName(EndpointNames.GetBatch)
            .WithSummary(EndpointSummaries.GetBatch)
            .WithDescription(EndpointDescriptions.GetBatch)
            .Produces<BatchStatusResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Agent certificate: pull fallback for agents without a command connection. No inputs; the office comes from the
        // certificate. Returns 200 with the effective settings, next sync time and pending commands.
        agent.MapGet(Routes.Config, GetConfigAsync)
            .WithName(EndpointNames.GetAgentConfig)
            .WithSummary(EndpointSummaries.GetAgentConfig)
            .WithDescription(EndpointDescriptions.GetAgentConfig)
            .Produces<AgentConfigResponse>();

        // No certificate needed: registers an agent once and issues its client certificate. Body: officeId,
        // enrolmentCode (one-time code from CIGAS Web) and agentVersion. Returns 201 with the PKCS#12 certificate, its
        // password, thumbprint, expiry and the CA certificate, or a problem if the code is wrong, expired or used.
        group.MapPost(Routes.Enrol, EnrolAsync)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Enrolment)
            .WithName(EndpointNames.Enrol)
            .WithSummary(EndpointSummaries.Enrol)
            .WithDescription(EndpointDescriptions.Enrol)
            .Produces<EnrolAgentResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    /// <summary>
    /// POST /api/v1/batches (agent certificate): receives a batch from an agent, checks its control totals and content hash, and stores it for the Sync Engine.
    /// Returns 201 with a receipt for a new batch, 200 with the original receipt if the batch was already received, or a problem response if it is rejected.
    /// </summary>
    /// <param name="http">Current request; the body is the batch JSON (gzip when Content-Encoding is gzip) and the calling office comes from the client certificate.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="options">Sync API settings, used for the maximum body size.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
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

    /// <summary>
    /// POST /api/v1/heartbeat (agent certificate): records the agent's status (version, pending count, last error, latest tally check).
    /// Returns 200 with the status of the office's recent batches, the next sync time, the config version and any pending commands.
    /// </summary>
    /// <param name="http">Current request; the calling office is read from its client certificate.</param>
    /// <param name="request">Body: agent and config version, last confirmed sequence, pending count, failed attempts, last error, whether the agent is stopping, and the latest tally result.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<HeartbeatResponse>, ProblemHttpResult>> RecordHeartbeatAsync(
        HttpContext http,
        HeartbeatRequest request,
        ICommandHandler<RecordHeartbeatCommand, HeartbeatResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<HeartbeatResponse> result = await handler.Handle(new RecordHeartbeatCommand(http.User.AgentOfficeId(), request), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/batches/{batchId} (agent certificate): reads the status of one batch sent by the calling office.
    /// Returns 200 with the status and the receipt, or 404 if the batch is unknown or belongs to another office.
    /// </summary>
    /// <param name="http">Current request; the calling office is read from its client certificate.</param>
    /// <param name="batchId">ID of the batch, as sent by the agent.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<BatchStatusResponse>, ProblemHttpResult>> GetBatchStatusAsync(
        HttpContext http,
        string batchId,
        IQueryHandler<GetBatchStatusQuery, BatchStatusResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<BatchStatusResponse> result = await handler.Handle(new GetBatchStatusQuery(http.User.AgentOfficeId(), batchId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/config (agent certificate): pull fallback for agents without a live command connection.
    /// Returns 200 with the office's effective settings, the next sync time and any pending commands.
    /// </summary>
    /// <param name="http">Current request; the calling office is read from its client certificate.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<AgentConfigResponse>, ProblemHttpResult>> GetConfigAsync(
        HttpContext http,
        IQueryHandler<GetAgentConfigQuery, AgentConfigResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<AgentConfigResponse> result = await handler.Handle(new GetAgentConfigQuery(http.User.AgentOfficeId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// POST /api/v1/enrol (no certificate yet): registers an agent once with a one-time enrolment code and issues its client certificate.
    /// Returns 201 with the certificate and private key (PKCS#12, base64), its password, thumbprint and expiry, and the CA certificate to pin; or a problem response if the code is wrong, expired or already used.
    /// </summary>
    /// <param name="request">Body: <c>officeId</c> is the office being enrolled; <c>enrolmentCode</c> is the one-time code issued through CIGAS Web; <c>agentVersion</c> is the installed agent version.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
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
