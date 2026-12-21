using Microsoft.AspNetCore.Authentication.Cookies;

namespace Cigas.AutoSync.WebApi.Authentication;

/// <summary>
/// Dashboard session (SAD 6.10): secure HTTP-only cookie, about 30 minutes, sliding. API callers get
/// 401/403 problem responses instead of redirects.
/// </summary>
internal static class DashboardCookieAuthentication
{
    public static void Configure(CookieAuthenticationOptions options, DashboardSettings settings)
    {
        options.Cookie.Name = settings.CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(settings.SessionMinutes);
        options.SlidingExpiration = true;
        options.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = context => WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized,
                ErrorCodes.Dashboard.NotAuthenticated, ErrorMessages.Dashboard.NotAuthenticated, ProblemTitles.Unauthorized),
            OnRedirectToAccessDenied = context => WriteProblemAsync(context.HttpContext, StatusCodes.Status403Forbidden,
                ErrorCodes.Command.NotAllowed, ErrorMessages.ActionReasons.RoleCannotAct, ProblemTitles.Forbidden)
        };
    }

    private static async Task WriteProblemAsync(HttpContext context, int status, string code, string detail, string title)
    {
        context.Response.StatusCode = status;
        var problems = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Extensions = { [ProblemExtensions.Code] = code }
            }
        });
    }
}
