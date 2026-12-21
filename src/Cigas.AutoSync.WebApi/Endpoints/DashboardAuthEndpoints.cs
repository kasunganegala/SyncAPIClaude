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

        group.MapPost(Routes.Login, LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Login)
            .WithName(EndpointNames.Login).WithSummary(EndpointSummaries.Login)
            .Produces<DashboardUserInfo>().ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost(Routes.Logout, LogoutAsync)
            .RequireAuthorization(PolicyNames.DashboardViewer)
            .WithName(EndpointNames.Logout).WithSummary(EndpointSummaries.Logout)
            .Produces(StatusCodes.Status204NoContent);

        group.MapGet(Routes.Me, GetMe)
            .RequireAuthorization(PolicyNames.DashboardViewer)
            .WithName(EndpointNames.Me).WithSummary(EndpointSummaries.Me)
            .Produces<DashboardUserInfo>();

        return app;
    }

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

    private static async Task<NoContent> LogoutAsync(HttpContext http, ICommandHandler<LogoutCommand> handler, CancellationToken cancellationToken)
    {
        await handler.Handle(new LogoutCommand(), cancellationToken);
        await http.SignOutAsync(AuthenticationSchemes.DashboardCookie);
        return TypedResults.NoContent();
    }

    private static Ok<DashboardUserInfo> GetMe(ClaimsPrincipal user) =>
        TypedResults.Ok(new DashboardUserInfo(
            int.Parse(user.FindFirstValue(ClaimNames.UserId) ?? "0", CultureInfo.InvariantCulture),
            user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            user.FindFirstValue(ClaimNames.DisplayName) ?? string.Empty,
            user.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            user.FindFirstValue(ClaimNames.HeadOfficeId)));

    public sealed record LoginRequest(string? UserName, string? Password);
}
