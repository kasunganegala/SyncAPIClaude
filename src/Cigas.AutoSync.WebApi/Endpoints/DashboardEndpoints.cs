using System.Globalization;
using System.Security.Claims;
using System.Text;
using Cigas.AutoSync.Application.Common;
using Cigas.AutoSync.Application.Features.ConfigManager.Commands;
using Cigas.AutoSync.Application.Features.Dashboard;
using Cigas.AutoSync.Application.Features.Dashboard.Actions;
using Cigas.AutoSync.Application.Features.Dashboard.Agents;
using Cigas.AutoSync.Application.Features.Dashboard.AuditLog;
using Cigas.AutoSync.Application.Features.Dashboard.Authentication;
using Cigas.AutoSync.Application.Features.Dashboard.Statistics;
using Cigas.AutoSync.Application.Features.Dashboard.Summary;
using Microsoft.AspNetCore.Authentication;

namespace Cigas.AutoSync.WebApi.Endpoints;

/// <summary>
/// Operations Dashboard API endpoints (SAD 6.8.6), including dashboard login, logout and current user (SAD 6.10).
/// Office scope is enforced in every query.
/// </summary>
public static class DashboardEndpoints
{
    /// <summary>Route templates. The URL carries the API version (SAD 6.6.3).</summary>
    private static class Routes
    {
        public const string Group = "/api/v1/dashboard";
        public const string AuthGroup = "/api/v1/dashboard/auth";
        public const string Login = "/login";
        public const string Logout = "/logout";
        public const string Me = "/me";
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

        // Builds the dashboard header for the user's offices. Query: date (business date, default today), headOfficeId,
        // officeType, agentStatus and q (search). Returns 200 with KPI tiles, counts per status and flag, and today's
        // slot progress.
        group.MapGet(Routes.Summary, GetSummaryAsync)
            .WithName(EndpointNames.DashboardSummary).WithSummary(EndpointSummaries.DashboardSummary)
            .WithDescription(EndpointDescriptions.DashboardSummary)
            .Produces<DashboardSummaryResponse>();

        // Totals the rows synced for the user's offices. Query: period (today or month). Returns 200 with the total,
        // today's rows, change against yesterday and a 14-day series.
        group.MapGet(Routes.RowStats, GetRowStatsAsync)
            .WithName(EndpointNames.DashboardRowStats).WithSummary(EndpointSummaries.DashboardRowStats)
            .WithDescription(EndpointDescriptions.DashboardRowStats)
            .Produces<RowStatsResponse>().ProducesValidationProblem();

        // Ranks the user's offices. Query: metric (rows or failures), period (today or month) and n (how many). Returns
        // 200 with the top offices.
        group.MapGet(Routes.TopAgents, GetTopAgentsAsync)
            .WithName(EndpointNames.DashboardTopAgents).WithSummary(EndpointSummaries.DashboardTopAgents)
            .WithDescription(EndpointDescriptions.DashboardTopAgents)
            .Produces<TopAgentsResponse>().ProducesValidationProblem();

        // Lists the user's offices with filters, sorting and paging. Query: the summary filters plus syncStatus, flag,
        // sort, page and pageSize. Returns 200 with one page of rows, each with its allowed actions.
        group.MapGet(Routes.Agents, GetAgentsAsync)
            .RequireAuthorization(PolicyNames.DashboardOperator)
            .WithName(EndpointNames.DashboardAgents).WithSummary(EndpointSummaries.DashboardAgents)
            .WithDescription(EndpointDescriptions.DashboardAgents)
            .Produces<PagedResult<AgentListItem>>().ProducesValidationProblem();

        // Exports the filtered agent list as CSV. Query: the same filters and sort as the agent list (no paging).
        // Returns 200 with the CSV file.
        group.MapGet(Routes.AgentsExport, ExportAgentsAsync)
            .RequireAuthorization(PolicyNames.DashboardOperator)
            .WithName(EndpointNames.DashboardAgentsExport).WithSummary(EndpointSummaries.DashboardAgentsExport)
            .WithDescription(EndpointDescriptions.DashboardAgentsExport)
            .Produces(StatusCodes.Status200OK, contentType: ContentTypes.Csv);

        // Reads everything about one office. Route: officeId is the office. Returns 200 with status, registry data,
        // recent batches, heartbeats, tally checks and commands, or 404.
        group.MapGet(Routes.AgentDetail, GetAgentDetailAsync)
            .RequireAuthorization(PolicyNames.DashboardOperator)
            .WithName(EndpointNames.DashboardAgentDetail).WithSummary(EndpointSummaries.DashboardAgentDetail)
            .WithDescription(EndpointDescriptions.DashboardAgentDetail)
            .Produces<AgentDetailResponse>().ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status403Forbidden);

        // Data for the Check dialog. Route: officeId is the office. Returns 200 with its oldest batch not yet applied
        // and that batch's Sync Engine state, or 404 if none.
        group.MapGet(Routes.ReceivedBatch, GetReceivedBatchAsync)
            .RequireAuthorization(PolicyNames.DashboardActor)
            .WithName(EndpointNames.DashboardReceivedBatch).WithSummary(EndpointSummaries.DashboardReceivedBatch)
            .WithDescription(EndpointDescriptions.DashboardReceivedBatch)
            .Produces<ReceivedBatchResponse>().ProducesProblem(StatusCodes.Status404NotFound);

        // Runs a row action (RETRY, CHECK, FORCE_SYNC, CHECK_STATUS or RECONFIG_PUSH) for one office. Route: officeId;
        // body: action and reason (audit text). Returns 202 with the command ID, 400 if not allowed now, 403 if out of
        // scope, or 404.
        group.MapPost(Routes.AgentAction, PostActionAsync)
            .RequireAuthorization(PolicyNames.DashboardActor)
            .WithName(EndpointNames.DashboardAgentAction).WithSummary(EndpointSummaries.DashboardAgentAction)
            .WithDescription(EndpointDescriptions.DashboardAgentAction)
            .Produces<AgentActionResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem().ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status403Forbidden);

        // Runs one action for up to 200 offices, skipping those where it is not allowed. Body: officeIds, action and
        // reason. Returns 202 with the commands queued and the offices skipped with reasons.
        group.MapPost(Routes.BulkAction, PostBulkActionAsync)
            .RequireAuthorization(PolicyNames.DashboardActor)
            .WithName(EndpointNames.DashboardBulkAction).WithSummary(EndpointSummaries.DashboardBulkAction)
            .WithDescription(EndpointDescriptions.DashboardBulkAction)
            .Produces<BulkActionResponse>(StatusCodes.Status202Accepted).ProducesValidationProblem();

        // Reads the delivery status of an action's command. Route: commandId is the ID the action returned. Returns 200
        // with status, attempts, times and the agent's reply, or 404.
        group.MapGet(Routes.ActionStatus, GetActionStatusAsync)
            .RequireAuthorization(PolicyNames.DashboardActor)
            .WithName(EndpointNames.DashboardActionStatus).WithSummary(EndpointSummaries.DashboardActionStatus)
            .WithDescription(EndpointDescriptions.DashboardActionStatus)
            .Produces<CommandStatusResponse>().ProducesProblem(StatusCodes.Status404NotFound);

        // Lists audit entries, newest first. Query: officeId, action, userName, from and to (business dates), page and
        // pageSize. Returns 200 with one page of entries.
        group.MapGet(Routes.AuditLog, GetAuditLogAsync)
            .RequireAuthorization(PolicyNames.Administrator)
            .WithName(EndpointNames.DashboardAuditLog).WithSummary(EndpointSummaries.DashboardAuditLog)
            .WithDescription(EndpointDescriptions.DashboardAuditLog)
            .Produces<PagedResult<AuditLogItem>>().ProducesValidationProblem();

        // Dashboard sign-in, sign-out and current user. Login is anonymous (rate limited); the others need a session.
        RouteGroupBuilder auth = app.MapGroup(Routes.AuthGroup).WithTags(EndpointTags.DashboardAuth);

        // Signs a dashboard user in. Body: userName and password. Returns 200 with the user's ID, name, display name and
        // role and sets the session cookie; 401 if the credentials are wrong or 403 if the account is locked.
        auth.MapPost(Routes.Login, LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Login)
            .WithName(EndpointNames.Login).WithSummary(EndpointSummaries.Login)
            .WithDescription(EndpointDescriptions.Login)
            .Produces<DashboardUserInfo>().ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        // Signs the user out and clears the session cookie. No inputs. Returns 204.
        auth.MapPost(Routes.Logout, LogoutAsync)
            .RequireAuthorization(PolicyNames.DashboardViewer)
            .WithName(EndpointNames.Logout).WithSummary(EndpointSummaries.Logout)
            .WithDescription(EndpointDescriptions.Logout)
            .Produces(StatusCodes.Status204NoContent);

        // Reads the signed-in user from the session cookie. No inputs. Returns 200 with ID, name, display name, role and
        // head office scope, or 401 if not signed in.
        auth.MapGet(Routes.Me, GetMe)
            .RequireAuthorization(PolicyNames.DashboardViewer)
            .WithName(EndpointNames.Me).WithSummary(EndpointSummaries.Me)
            .WithDescription(EndpointDescriptions.Me)
            .Produces<DashboardUserInfo>();

        return app;
    }

    /// <summary>
    /// GET /api/v1/dashboard/summary: builds the dashboard header for the offices the user can see.
    /// Returns 200 with the KPI tiles, counts per last sync status, agent status and alert flag, and progress of today's sync slots.
    /// </summary>
    /// <param name="filter">Query: <c>date</c> is the business date (default today); <c>headOfficeId</c>, <c>officeType</c> and <c>agentStatus</c> filter the offices; <c>q</c> searches office ID, name or location.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<DashboardSummaryResponse>, ProblemHttpResult>> GetSummaryAsync(
        [AsParameters] FilterParameters filter,
        IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<DashboardSummaryResponse> result = await handler.Handle(new GetDashboardSummaryQuery(filter.ToFilter()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/dashboard/stats/rows: totals the rows synced for the user's offices.
    /// Returns 200 with the total for the period, today's rows, the change against the previous day and a 14-day series.
    /// </summary>
    /// <param name="period">Query: <c>today</c> (default) or <c>month</c>.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<RowStatsResponse>, ProblemHttpResult>> GetRowStatsAsync(
        string? period, IQueryHandler<GetRowStatsQuery, RowStatsResponse> handler, CancellationToken cancellationToken)
    {
        Result<RowStatsResponse> result = await handler.Handle(new GetRowStatsQuery(period ?? StatPeriods.Today), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/dashboard/stats/top: ranks the user's offices by rows synced or by failures.
    /// Returns 200 with the top offices for the chosen metric and period.
    /// </summary>
    /// <param name="metric">Query: <c>rows</c> or <c>failures</c>.</param>
    /// <param name="period">Query: <c>today</c> (default) or <c>month</c>.</param>
    /// <param name="n">Query: how many offices to return (default and maximum come from the dashboard settings).</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<TopAgentsResponse>, ProblemHttpResult>> GetTopAgentsAsync(
        string? metric, string? period, int? n, IQueryHandler<GetTopAgentsQuery, TopAgentsResponse> handler, CancellationToken cancellationToken)
    {
        Result<TopAgentsResponse> result = await handler.Handle(
            new GetTopAgentsQuery(metric ?? StatMetrics.Rows, period ?? StatPeriods.Today, n), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/dashboard/agents: lists the user's offices, one row per agent, with filters, sorting and paging.
    /// Returns 200 with one page of rows; each row includes its status, flags and which actions are allowed.
    /// </summary>
    /// <param name="parameters">Query: the summary filters (<c>date</c>, <c>headOfficeId</c>, <c>officeType</c>, <c>agentStatus</c>, <c>q</c>) plus <c>syncStatus</c> and <c>flag</c> filters, <c>sort</c> (column, prefix - for descending), <c>page</c> and <c>pageSize</c>.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<PagedResult<AgentListItem>>, ProblemHttpResult>> GetAgentsAsync(
        [AsParameters] AgentListParameters parameters,
        IQueryHandler<GetAgentsQuery, PagedResult<AgentListItem>> handler,
        CancellationToken cancellationToken)
    {
        Result<PagedResult<AgentListItem>> result = await handler.Handle(parameters.ToQuery(exportAll: false), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/dashboard/agents/export: exports the filtered agent list as a CSV file (all matching rows, not one page).
    /// Returns 200 with the CSV file.
    /// </summary>
    /// <param name="parameters">Query: the same filters and sorting as the agent list; paging is ignored.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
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

    /// <summary>
    /// GET /api/v1/dashboard/agents/{officeId}: reads everything about one office for the detail view.
    /// Returns 200 with the office's status, registry data, recent batches, heartbeats, tally checks and commands, or 404 if the office is unknown or outside the user's scope.
    /// </summary>
    /// <param name="officeId">Office ID of the agent.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<AgentDetailResponse>, ProblemHttpResult>> GetAgentDetailAsync(
        string officeId, IQueryHandler<GetAgentDetailQuery, AgentDetailResponse> handler, CancellationToken cancellationToken)
    {
        Result<AgentDetailResponse> result = await handler.Handle(new GetAgentDetailQuery(officeId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/dashboard/agents/{officeId}/received-batch: reads the office's oldest batch not yet applied to Central DB, for the Check dialog.
    /// Returns 200 with the batch, its control totals and its Sync Engine state (queued, processing, held or rejected), or 404 if the office is unknown or has no such batch.
    /// </summary>
    /// <param name="officeId">Office ID of the agent.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<ReceivedBatchResponse>, ProblemHttpResult>> GetReceivedBatchAsync(
        string officeId, IQueryHandler<GetReceivedBatchQuery, ReceivedBatchResponse> handler, CancellationToken cancellationToken)
    {
        Result<ReceivedBatchResponse> result = await handler.Handle(new GetReceivedBatchQuery(officeId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// POST /api/v1/dashboard/agents/{officeId}/actions: runs a row action (RETRY, CHECK, FORCE_SYNC, CHECK_STATUS or RECONFIG_PUSH) for one office, usually by queuing a command.
    /// Returns 202 with the command ID and status, 400 if the action is not allowed for the office's current state, 403 if the office is outside the user's scope, or 404 if it is unknown.
    /// </summary>
    /// <param name="officeId">Office ID of the agent.</param>
    /// <param name="request">Body: <c>action</c> is the action name; <c>reason</c> is kept in the audit log.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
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

    /// <summary>
    /// POST /api/v1/dashboard/agents/actions/bulk: runs one action for up to 200 offices; offices where it is not allowed are skipped.
    /// Returns 202 with the commands queued and the offices skipped, with the reason for each.
    /// </summary>
    /// <param name="request">Body: <c>officeIds</c> lists the offices; <c>action</c> is the action name; <c>reason</c> is kept in the audit log.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Accepted<BulkActionResponse>, ProblemHttpResult>> PostBulkActionAsync(
        BulkActionRequest request,
        ICommandHandler<PostBulkActionCommand, BulkActionResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<BulkActionResponse> result = await handler.Handle(
            new PostBulkActionCommand(request.OfficeIds ?? [], request.Action?.ToUpperInvariant() ?? string.Empty, request.Reason), cancellationToken);
        return result.IsSuccess ? TypedResults.Accepted((string?)null, result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/dashboard/actions/{commandId}: reads the delivery status of the command an action queued.
    /// Returns 200 with the status, attempts, timestamps and the agent's reply, or 404 if it is unknown or outside the user's scope.
    /// </summary>
    /// <param name="commandId">ID of the command returned by the action.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<CommandStatusResponse>, ProblemHttpResult>> GetActionStatusAsync(
        Guid commandId, IQueryHandler<GetCommandStatusQuery, CommandStatusResponse> handler, CancellationToken cancellationToken)
    {
        Result<CommandStatusResponse> result = await handler.Handle(new GetCommandStatusQuery(commandId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }

    /// <summary>
    /// GET /api/v1/dashboard/audit-log: lists audit entries (actions, configuration changes, commands, logins), newest first.
    /// Returns 200 with one page of entries.
    /// </summary>
    /// <param name="officeId">Query: only entries for this office.</param>
    /// <param name="action">Query: only entries with this action, for example DASHBOARD_ACTION.</param>
    /// <param name="userName">Query: only entries by this user.</param>
    /// <param name="from">Query: first business date to include.</param>
    /// <param name="to">Query: last business date to include.</param>
    /// <param name="page">Query: page number, starting at 1.</param>
    /// <param name="pageSize">Query: entries per page.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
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

    /// <summary>
    /// POST /api/v1/dashboard/auth/login: checks a dashboard user's name and password and starts a session.
    /// Returns 200 with the user's ID, name, display name and role, and sets the HTTP-only session cookie; 401 if the credentials are wrong, or 403 if the account is locked.
    /// </summary>
    /// <param name="request">Body: <c>userName</c> and <c>password</c> of the dashboard user.</param>
    /// <param name="http">Current request, used to sign in and set the cookie.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<Results<Ok<DashboardUserInfo>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        HttpContext http,
        ICommandHandler<LoginCommand, DashboardUserInfo> handler,
        CancellationToken cancellationToken)
    {
        Result<DashboardUserInfo> result = await handler.Handle(new LoginCommand(request.UserName ?? string.Empty, request.Password ?? string.Empty), cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        DashboardUserInfo user = result.Value;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Role, user.Role),
            new(ClaimNames.UserId, user.UserId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimNames.DisplayName, user.DisplayName)
        };
        if (!string.IsNullOrEmpty(user.HeadOfficeId))
        {
            claims.Add(new Claim(ClaimNames.HeadOfficeId, user.HeadOfficeId));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationSchemes.DashboardCookie));
        await http.SignInAsync(AuthenticationSchemes.DashboardCookie, principal, new AuthenticationProperties { IsPersistent = false });
        return TypedResults.Ok(user);
    }

    /// <summary>
    /// POST /api/v1/dashboard/auth/logout: ends the session and clears the session cookie.
    /// Returns 204.
    /// </summary>
    /// <param name="http">Current request, used to sign out.</param>
    /// <param name="handler">Application handler that runs the request.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects or the request times out.</param>
    private static async Task<NoContent> LogoutAsync(HttpContext http, ICommandHandler<LogoutCommand> handler, CancellationToken cancellationToken)
    {
        await handler.Handle(new LogoutCommand(), cancellationToken);
        await http.SignOutAsync(AuthenticationSchemes.DashboardCookie);
        return TypedResults.NoContent();
    }

    /// <summary>
    /// GET /api/v1/dashboard/auth/me: reads the signed-in user from the session cookie.
    /// Returns 200 with the user's ID, name, display name, role and head office scope, or 401 if there is no session.
    /// </summary>
    /// <param name="user">The signed-in user from the session cookie.</param>
    private static Ok<DashboardUserInfo> GetMe(ClaimsPrincipal user) =>
        TypedResults.Ok(new DashboardUserInfo(
            int.Parse(user.FindFirstValue(ClaimNames.UserId) ?? "0", CultureInfo.InvariantCulture),
            user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            user.FindFirstValue(ClaimNames.DisplayName) ?? string.Empty,
            user.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            user.FindFirstValue(ClaimNames.HeadOfficeId)));

    public sealed record LoginRequest(string? UserName, string? Password);
}
