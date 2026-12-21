using System.Security.Claims;

namespace Cigas.AutoSync.WebApi.Common;

/// <summary>Request ID and caller address of the current HTTP request.</summary>
internal sealed class HttpRequestContext(IHttpContextAccessor accessor) : IRequestContext
{
    public string RequestId => accessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N");

    public string? RemoteIp => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}

/// <summary>The signed-in dashboard user, from the session cookie claims.</summary>
internal sealed class HttpUserContext(IHttpContextAccessor accessor) : IUserContext
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true && User.FindFirstValue(ClaimTypes.Role) is not null;

    public string UserName => User?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    public string Role => User?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    public string? HeadOfficeId => User?.FindFirstValue(ClaimNames.HeadOfficeId);
}

internal static class ClaimsPrincipalExtensions
{
    /// <summary>Office ID of an authenticated agent (from its client certificate).</summary>
    public static string AgentOfficeId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimNames.OfficeId) ?? string.Empty;
}
