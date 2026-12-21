using System.Security.Claims;
using Serilog.Context;

namespace Cigas.AutoSync.WebApi.Middleware;

/// <summary>
/// Gives every request a request ID (from X-Request-ID or new), returns it in the response and adds it,
/// with the office ID or user name, to every log entry (SAD 6.13).
/// </summary>
internal sealed class RequestCorrelationMiddleware(RequestDelegate next)
{
    private const int MaxRequestIdLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        string? incoming = context.Request.Headers[HeaderNames.RequestId];
        string requestId = !string.IsNullOrWhiteSpace(incoming) && incoming.Length <= MaxRequestIdLength && incoming.All(IsSafe)
            ? incoming
            : Guid.NewGuid().ToString("N");

        context.TraceIdentifier = requestId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderNames.RequestId] = requestId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty(LogProperties.RequestId, requestId))
        {
            await next(context);
        }
    }

    private static bool IsSafe(char c) => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.';
}

/// <summary>Adds the authenticated office ID or user name to log entries (runs after authentication).</summary>
internal sealed class IdentityLogContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        string? officeId = context.User.FindFirstValue(ClaimNames.OfficeId);
        string? userName = officeId is null ? context.User.FindFirstValue(ClaimTypes.Name) : null;

        using (LogContext.PushProperty(LogProperties.OfficeId, officeId))
        using (LogContext.PushProperty(LogProperties.UserName, userName))
        {
            await next(context);
        }
    }
}
