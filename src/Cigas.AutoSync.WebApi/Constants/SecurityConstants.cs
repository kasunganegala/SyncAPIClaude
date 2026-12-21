namespace Cigas.AutoSync.WebApi.Constants;

public static class AuthenticationSchemes
{
    public const string AgentCertificate = "AgentCertificate";
    public const string DashboardCookie = "DashboardCookie";
}

public static class PolicyNames
{
    /// <summary>A Sync Agent with a registered, active client certificate.</summary>
    public const string ActiveAgent = "ActiveAgent";

    /// <summary>Every dashboard role (summary, statistics).</summary>
    public const string DashboardViewer = "DashboardViewer";

    /// <summary>Roles that can open the agent list and detail.</summary>
    public const string DashboardOperator = "DashboardOperator";

    /// <summary>Roles that can post actions and read configuration (Administrator, Operations officer).</summary>
    public const string DashboardActor = "DashboardActor";

    public const string Administrator = "Administrator";
}

public static class ClaimNames
{
    public const string OfficeId = "office_id";
    public const string HeadOfficeId = "head_office_id";
    public const string AgentStatus = "agent_status";
    public const string UserId = "user_id";
    public const string DisplayName = "display_name";
}

public static class RateLimitPolicies
{
    public const string PerOffice = "per-office";
    public const string Enrolment = "enrolment";
    public const string Login = "login";
}

public static class HeaderNames
{
    public const string RequestId = "X-Request-ID";
    public const string RetryAfter = "Retry-After";
    public const string ContentEncoding = "Content-Encoding";
    public const string Gzip = "gzip";
}

public static class ProblemExtensions
{
    public const string Code = "code";
    public const string RequestId = "requestId";
    public const string TraceId = "traceId";
    public const string Errors = "errors";
}

public static class LogProperties
{
    public const string RequestId = "RequestId";
    public const string OfficeId = "OfficeId";
    public const string UserName = "UserName";
}

public static class HubGroups
{
    public const string AllOffices = "offices:all";
    public const string HeadOfficePrefix = "offices:ho:";
    public const string SummaryOnly = "summary";
    public const string ScopedOffices = "offices:scoped";
}

public static class HubMethods
{
    public const string DashboardEvent = "DashboardEvent";
}

public static class EndpointTags
{
    public const string SyncApi = "Sync API";
    public const string ConfigManager = "Configuration Manager API";
    public const string Dashboard = "Operations Dashboard API";
    public const string DashboardAuth = "Dashboard Authentication";
}

public static class ContentTypes
{
    public const string Csv = "text/csv";
    public const string CsvFileName = "agents.csv";
    public const string Json = "application/json";
}

public static class ProblemTitles
{
    public const string Validation = "Validation failed";
    public const string NotFound = "Not found";
    public const string Conflict = "Conflict";
    public const string Unauthorized = "Unauthorized";
    public const string Forbidden = "Forbidden";
    public const string PayloadTooLarge = "Payload too large";
    public const string TooManyRequests = "Too many requests";
    public const string Unavailable = "Service unavailable";
    public const string Timeout = "Timeout";
    public const string Failure = "Request failed";
}

public static class WebApiLogMessages
{
    public const string UnhandledException = "Unhandled exception for {Method} {Path} (request {RequestId})";
    public const string ConcurrentChange = "Concurrent change rejected for {Method} {Path} (request {RequestId}); nothing was saved";
    public const string AgentAuthenticationFailed = "Agent certificate {Thumbprint} rejected: {Reason}";
    public const string RequestLogTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    public const string DashboardEventFailed = "Could not deliver dashboard event {EventType} to SignalR clients";
}
