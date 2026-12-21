using System.Globalization;
using System.Security.Claims;
using Cigas.AutoSync.Application.Features.Dashboard.Authentication;
using Microsoft.AspNetCore.Authentication;

namespace Cigas.AutoSync.WebApi.Endpoints;

/// <summary>Dashboard login with user name and password; creates the HTTP-only session cookie (SAD 6.10).</summary>
public static class DashboardAuthEndpoints
{
    /// <summary>Route templates. The URL carries the API version (SAD 6.6.3).</summary>
    private static class Routes
    {
        public const string Group = "/api/v1/dashboard/auth";
        public const string Login = "/login";
        public const string Logout = "/logout";
        public const string Me = "/me";
    }

    public static IEndpointRouteBuilder MapDashboardAuthEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup(Routes.Group).WithTags(EndpointTags.DashboardAuth);

        // Signs a dashboard user in. Body: userName and password. Returns 200 with the user's ID, name, display name and
        // role and sets the session cookie; 401 if the credentials are wrong or 403 if the account is locked.
        group.MapPost(Routes.Login, LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Login)
            .WithName(EndpointNames.Login).WithSummary(EndpointSummaries.Login)
            .Produces<DashboardUserInfo>().ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        // Signs the user out and clears the session cookie. No inputs. Returns 204.
        group.MapPost(Routes.Logout, LogoutAsync)
            .RequireAuthorization(PolicyNames.DashboardViewer)
            .WithName(EndpointNames.Logout).WithSummary(EndpointSummaries.Logout)
            .Produces(StatusCodes.Status204NoContent);

        // Reads the signed-in user from the session cookie. No inputs. Returns 200 with ID, name, display name, role and
        // head office scope, or 401 if not signed in.
        group.MapGet(Routes.Me, GetMe)
            .RequireAuthorization(PolicyNames.DashboardViewer)
            .WithName(EndpointNames.Me).WithSummary(EndpointSummaries.Me)
            .Produces<DashboardUserInfo>();

        return app;
    }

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
