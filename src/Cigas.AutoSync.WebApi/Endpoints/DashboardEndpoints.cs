using System.Globalization;
using System.Text;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Features.ConfigManager.Commands;
using Cigas.AutoSync.Application.Features.Dashboard;
using Cigas.AutoSync.Application.Features.Dashboard.Actions;
using Cigas.AutoSync.Application.Features.Dashboard.Agents;
using Cigas.AutoSync.Application.Features.Dashboard.AuditLog;
using Cigas.AutoSync.Application.Features.Dashboard.Statistics;
using Cigas.AutoSync.Application.Features.Dashboard.Summary;

namespace Cigas.AutoSync.WebApi.Endpoints;

/// <summary>Operations Dashboard API endpoints (SAD 6.8.6). Office scope is enforced in every query.</summary>
public static class DashboardEndpoints
{
    /// <summary>Route templates. The URL carries the API version (SAD 6.6.3).</summary>
    private static class Routes
    {
        public const string Group = "/api/v1/dashboard";
        public const string Summary = "/summary";
        public const string Agents = "/agents";
        public const string AgentsExport = "/agents/export";
        public const string AgentDetail = "/agents/{officeId}";
        public const string ReceivedBatch = "/agents/{officeId}/received-batch";
        public const string RowStats = "/stats/rows";
        public const string TopAgents = "/stats/top";
        public const string AgentAction = "/agents/{officeId}/actions";
        public const string BulkAction = "/agents/actions/bulk";
        public const string ActionStatus = "/actions/{commandId:guid}";
        public const string AuditLog = "/audit-log";
    }

    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup(Routes.Group)
            .WithTags(EndpointTags.Dashboard)
            .RequireAuthorization(PolicyNames.DashboardViewer);

        group.MapGet(Routes.Summary, GetSummaryAsync)
            .WithName(EndpointNames.DashboardSummary).WithSummary(EndpointSummaries.DashboardSummary)
            .Produces<DashboardSummaryResponse>();

        group.MapGet(Routes.RowStats, GetRowStatsAsync)
            .WithName(EndpointNames.DashboardRowStats).WithSummary(EndpointSummaries.DashboardRowStats)
            .Produces<RowStatsResponse>().ProducesValidationProblem();

        group.MapGet(Routes.TopAgents, GetTopAgentsAsync)
            .WithName(EndpointNames.DashboardTopAgents).WithSummary(EndpointSummaries.DashboardTopAgents)
            .Produces<TopAgentsResponse>().ProducesValidationProblem();

        group.MapGet(Routes.Agents, GetAgentsAsync)
            .RequireAuthorization(PolicyNames.DashboardOperator)
            .WithName(EndpointNames.DashboardAgents).WithSummary(EndpointSummaries.DashboardAgents)
            .Produces<PagedResult<AgentListItem>>().ProducesValidationProblem();

        group.MapGet(Routes.AgentsExport, ExportAgentsAsync)
            .RequireAuthorization(PolicyNames.DashboardOperator)
            .WithName(EndpointNames.DashboardAgentsExport).WithSummary(EndpointSummaries.DashboardAgentsExport)
            .Produces(StatusCodes.Status200OK, contentType: ContentTypes.Csv);

        group.MapGet(Routes.AgentDetail, GetAgentDetailAsync)
            .RequireAuthorization(PolicyNames.DashboardOperator)
            .WithName(EndpointNames.DashboardAgentDetail).WithSummary(EndpointSummaries.DashboardAgentDetail)
            .Produces<AgentDetailResponse>().ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet(Routes.ReceivedBatch, GetReceivedBatchAsync)
            .RequireAuthorization(PolicyNames.DashboardActor)
            .WithName(EndpointNames.DashboardReceivedBatch).WithSummary(EndpointSummaries.DashboardReceivedBatch)
            .Produces<ReceivedBatchResponse>().ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost(Routes.AgentAction, PostActionAsync)
            .RequireAuthorization(PolicyNames.DashboardActor)
            .WithName(EndpointNames.DashboardAgentAction).WithSummary(EndpointSummaries.DashboardAgentAction)
            .Produces<AgentActionResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem().ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost(Routes.BulkAction, PostBulkActionAsync)
            .RequireAuthorization(PolicyNames.DashboardActor)
            .WithName(EndpointNames.DashboardBulkAction).WithSummary(EndpointSummaries.DashboardBulkAction)
            .Produces<BulkActionResponse>(StatusCodes.Status202Accepted).ProducesValidationProblem();

        group.MapGet(Routes.ActionStatus, GetActionStatusAsync)
            .RequireAuthorization(PolicyNames.DashboardActor)
            .WithName(EndpointNames.DashboardActionStatus).WithSummary(EndpointSummaries.DashboardActionStatus)
            .Produces<CommandStatusResponse>().ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet(Routes.AuditLog, GetAuditLogAsync)
            .RequireAuthorization(PolicyNames.Administrator)
            .WithName(EndpointNames.DashboardAuditLog).WithSummary(EndpointSummaries.DashboardAuditLog)
            .Produces<PagedResult<AuditLogItem>>().ProducesValidationProblem();

        return app;
    }

    private static async Task<Results<Ok<DashboardSummaryResponse>, ProblemHttpResult>> GetSummaryAsync(
        [AsParameters] FilterParameters filter,
        IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<DashboardSummaryResponse> result = await handler.Handle(new GetDashboardSummaryQuery(filter.ToFilter()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<RowStatsResponse>, ProblemHttpResult>> GetRowStatsAsync(
        string? period, IQueryHandler<GetRowStatsQuery, RowStatsResponse> handler, CancellationToken cancellationToken)
    {
        Result<RowStatsResponse> result = await handler.Handle(new GetRowStatsQuery(period ?? StatPeriods.Today), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<TopAgentsResponse>, ProblemHttpResult>> GetTopAgentsAsync(
        string? metric, string? period, int? n, IQueryHandler<GetTopAgentsQuery, TopAgentsResponse> handler, CancellationToken cancellationToken)
    {
        Result<TopAgentsResponse> result = await handler.Handle(
            new GetTopAgentsQuery(metric ?? StatMetrics.Rows, period ?? StatPeriods.Today, n), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<PagedResult<AgentListItem>>, ProblemHttpResult>> GetAgentsAsync(
        [AsParameters] AgentListParameters parameters,
        IQueryHandler<GetAgentsQuery, PagedResult<AgentListItem>> handler,
        CancellationToken cancellationToken)
    {
        Result<PagedResult<AgentListItem>> result = await handler.Handle(parameters.ToQuery(exportAll: false), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> ExportAgentsAsync(
        [AsParameters] AgentListParameters parameters,
        IQueryHandler<GetAgentsQuery, PagedResult<AgentListItem>> handler,
        CancellationToken cancellationToken)
    {
        Result<PagedResult<AgentListItem>> result = await handler.Handle(parameters.ToQuery(exportAll: true), cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        var csv = new StringBuilder().AppendLine(CsvHeaders.AgentList);
        foreach (AgentListItem a in result.Value.Items)
        {
            csv.AppendJoin(',',
                Csv(a.OfficeId), Csv(a.OfficeName), Csv(a.Location), Csv(a.OfficeType), Csv(a.HeadOfficeId), Csv(a.AgentStatus),
                Csv(a.LastSyncAt?.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)), Csv(a.LastSyncStatus),
                Csv(string.Join(';', a.Flags)), Csv(a.AgentVersion)).AppendLine();
        }

        return TypedResults.File(Encoding.UTF8.GetBytes(csv.ToString()), ContentTypes.Csv, ContentTypes.CsvFileName);
    }

    private static async Task<Results<Ok<AgentDetailResponse>, ProblemHttpResult>> GetAgentDetailAsync(
        string officeId, IQueryHandler<GetAgentDetailQuery, AgentDetailResponse> handler, CancellationToken cancellationToken)
    {
        Result<AgentDetailResponse> result = await handler.Handle(new GetAgentDetailQuery(officeId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<ReceivedBatchResponse>, ProblemHttpResult>> GetReceivedBatchAsync(
        string officeId, IQueryHandler<GetReceivedBatchQuery, ReceivedBatchResponse> handler, CancellationToken cancellationToken)
    {
        Result<ReceivedBatchResponse> result = await handler.Handle(new GetReceivedBatchQuery(officeId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Accepted<AgentActionResponse>, ProblemHttpResult>> PostActionAsync(
        string officeId,
        AgentActionRequest request,
        ICommandHandler<PostAgentActionCommand, AgentActionResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<AgentActionResponse> result = await handler.Handle(
            new PostAgentActionCommand(officeId, request.Action?.ToUpperInvariant() ?? string.Empty, request.Reason), cancellationToken);
        return result.IsSuccess ? TypedResults.Accepted((string?)null, result.Value) : result.ToProblem();
    }

    private static async Task<Results<Accepted<BulkActionResponse>, ProblemHttpResult>> PostBulkActionAsync(
        BulkActionRequest request,
        ICommandHandler<PostBulkActionCommand, BulkActionResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<BulkActionResponse> result = await handler.Handle(
            new PostBulkActionCommand(request.OfficeIds ?? [], request.Action?.ToUpperInvariant() ?? string.Empty, request.Reason), cancellationToken);
        return result.IsSuccess ? TypedResults.Accepted((string?)null, result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<CommandStatusResponse>, ProblemHttpResult>> GetActionStatusAsync(
        Guid commandId, IQueryHandler<GetCommandStatusQuery, CommandStatusResponse> handler, CancellationToken cancellationToken)
    {
        Result<CommandStatusResponse> result = await handler.Handle(new GetCommandStatusQuery(commandId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static async Task<Results<Ok<PagedResult<AuditLogItem>>, ProblemHttpResult>> GetAuditLogAsync(
        string? officeId, string? action, string? userName, DateOnly? from, DateOnly? to, int? page, int? pageSize,
        IQueryHandler<GetAuditLogQuery, PagedResult<AuditLogItem>> handler,
        CancellationToken cancellationToken)
    {
        Result<PagedResult<AuditLogItem>> result = await handler.Handle(
            new GetAuditLogQuery(officeId, action, userName, from, to, page ?? 1, pageSize), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Quote, escape quotes and stop spreadsheet formula injection.
        string safe = value.Length > 0 && "=+-@".Contains(value[0], StringComparison.Ordinal) ? "'" + value : value;
        return "\"" + safe.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    /// <summary>Page filters (SAD 6.8.3): date, head office, office type, agent status, search.</summary>
    public sealed record FilterParameters(DateOnly? Date, string? HeadOfficeId, string? OfficeType, string? AgentStatus, string? Q)
    {
        public DashboardFilter ToFilter() => new()
        {
            Date = Date, HeadOfficeId = HeadOfficeId, OfficeType = OfficeType, AgentStatus = AgentStatus, Q = Q
        };
    }

    public sealed record AgentListParameters(
        DateOnly? Date, string? HeadOfficeId, string? OfficeType, string? AgentStatus, string? Q,
        string? SyncStatus, string? Flag, string? Sort, int? Page, int? PageSize)
    {
        public GetAgentsQuery ToQuery(bool exportAll) => new()
        {
            Filter = new DashboardFilter { Date = Date, HeadOfficeId = HeadOfficeId, OfficeType = OfficeType, AgentStatus = AgentStatus, Q = Q },
            SyncStatus = SyncStatus,
            Flag = Flag,
            Sort = Sort,
            Page = Page ?? 1,
            PageSize = PageSize,
            ExportAll = exportAll
        };
    }

    public sealed record AgentActionRequest(string? Action, string? Reason);

    public sealed record BulkActionRequest(IReadOnlyList<string>? OfficeIds, string? Action, string? Reason);
}
