using System.Globalization;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Cigas.AutoSync.Infrastructure.Security;
using Cigas.AutoSync.WebApi.Authentication;
using Cigas.AutoSync.WebApi.Hubs;
using Cigas.AutoSync.WebApi.OpenApi;
using Microsoft.AspNetCore.Authentication.Certificate;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace Cigas.AutoSync.WebApi;

/// <summary>Registers the presentation layer: authentication, authorisation, problem details, rate limits, SignalR and the OpenAPI document.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// OpenAPI document (Microsoft.AspNetCore.OpenApi) and the Scalar API reference UI, both Development only.
    /// The document is served at /openapi/v1.json and Scalar at /scalar.
    /// </summary>
    private static class ApiDocument
    {
        public const string Name = "v1";
        public const string Title = "CIGAS Auto Sync API";
        public const string Description = "Sync API (SAD 6.6), Configuration Manager API (SAD 6.9) and Dashboard API (SAD 6.8).";
    }

    public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        SyncApiConfigurations settings = configuration.GetSection(SyncApiConfigurations.SectionName).Get<SyncApiConfigurations>() ?? new();

        services.AddHttpContextAccessor();
        services.Replace(ServiceDescriptor.Scoped<IRequestContext, HttpRequestContext>());
        services.Replace(ServiceDescriptor.Scoped<IUserContext, HttpUserContext>());

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        // Error handling: IExceptionHandler + IProblemDetailsService; expected failures use the Result pattern.
        services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsSetup.Customize);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddAuthenticationAndAuthorization(settings);
        services.AddRateLimits(settings);
        services.AddRequestTimeouts(options =>
            options.AddPolicy(RequestTimeoutPolicies.SyncApi, TimeSpan.FromSeconds(settings.SyncApi.RequestTimeoutSeconds)));

        services.AddSignalR().AddJsonProtocol(options =>
            options.PayloadSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);
        services.AddScoped<IDashboardEventSink, SignalRDashboardEventSink>();

        services.AddOpenApi(ApiDocument.Name, options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = ApiDocument.Title,
                    Version = ApiDocument.Name,
                    Description = ApiDocument.Description
                };
                return Task.CompletedTask;
            });
            options.AddDocumentTransformer<AuthenticationTransformer>();
            options.AddOperationTransformer<AuthenticationTransformer>();
        });

        return services;
    }

    /// <summary>Maps the OpenAPI document and the Scalar API reference UI (call in Development only).</summary>
    public static WebApplication MapApiReference(this WebApplication app)
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options => options.WithTitle(ApiDocument.Title));
        return app;
    }

    /// <summary>Lets Kestrel ask for a client certificate (agents) without requiring one (dashboard users).</summary>
    public static IWebHostBuilder AllowClientCertificates(this IWebHostBuilder webHost) =>
        webHost.ConfigureKestrel(options =>
            options.ConfigureHttpsDefaults(https =>
            {
                https.ClientCertificateMode = ClientCertificateMode.AllowCertificate;
                // The agent CA is private, so the OS chain check would reject every agent at the TLS layer.
                // Accept the certificate here; the certificate authentication handler validates it against the CIGAS CA.
                https.AllowAnyClientCertificate();
            }));

    private static void AddAuthenticationAndAuthorization(this IServiceCollection services, SyncApiConfigurations settings)
    {
        services.AddAuthentication(AuthenticationSchemes.DashboardCookie)
            .AddCookie(AuthenticationSchemes.DashboardCookie, options => DashboardCookieAuthentication.Configure(options, settings.Dashboard))
            .AddCertificate(AuthenticationSchemes.AgentCertificate, options => AgentCertificateAuthentication.Configure(options, settings.AgentAuthentication));

        // Trust the CIGAS agent CA for agent certificates.
        services.AddOptions<CertificateAuthenticationOptions>(AuthenticationSchemes.AgentCertificate)
            .Configure<IAgentCaProvider>(AgentCertificateAuthentication.TrustAgentCa);

        if (settings.AgentAuthentication.AllowForwardedCertificate)
        {
            // TLS can end at IIS/ARR or the load balancer, which forwards the client certificate in a header.
            services.AddCertificateForwarding(options => options.CertificateHeader = settings.AgentAuthentication.CertificateForwardingHeader);
        }

        services.AddAuthorizationBuilder()
            .AddPolicy(PolicyNames.ActiveAgent, policy => policy
                .AddAuthenticationSchemes(AuthenticationSchemes.AgentCertificate)
                .RequireAuthenticatedUser()
                .RequireClaim(ClaimNames.OfficeId)
                .RequireClaim(ClaimNames.AgentStatus, AgentRegistryStatuses.Active))
            .AddPolicy(PolicyNames.DashboardViewer, policy => policy
                .AddAuthenticationSchemes(AuthenticationSchemes.DashboardCookie)
                .RequireRole(DashboardRoles.Administrator, DashboardRoles.OperationsOfficer, DashboardRoles.HeadOfficeUser, DashboardRoles.TreasuryViewer))
            .AddPolicy(PolicyNames.DashboardOperator, policy => policy
                .AddAuthenticationSchemes(AuthenticationSchemes.DashboardCookie)
                .RequireRole(DashboardRoles.Administrator, DashboardRoles.OperationsOfficer, DashboardRoles.HeadOfficeUser))
            .AddPolicy(PolicyNames.DashboardActor, policy => policy
                .AddAuthenticationSchemes(AuthenticationSchemes.DashboardCookie)
                .RequireRole(DashboardRoles.Administrator, DashboardRoles.OperationsOfficer))
            .AddPolicy(PolicyNames.Administrator, policy => policy
                .AddAuthenticationSchemes(AuthenticationSchemes.DashboardCookie)
                .RequireRole(DashboardRoles.Administrator));
    }

    private static void AddRateLimits(this IServiceCollection services, SyncApiConfigurations settings)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Limits apply per certificate (office), never per source IP: many offices share proxy addresses (SAD 6.9.6).
            options.AddPolicy(RateLimitPolicies.PerOffice, http => RateLimitPartition.GetFixedWindowLimiter(
                http.User.FindFirstValue(ClaimNames.OfficeId) ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = settings.SyncApi.RateLimitPermitLimit,
                    Window = TimeSpan.FromSeconds(settings.SyncApi.RateLimitWindowSeconds),
                    QueueLimit = 0
                }));

            options.AddPolicy(RateLimitPolicies.Enrolment, _ => RateLimitPartition.GetFixedWindowLimiter(
                RateLimitPolicies.Enrolment,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

            options.AddPolicy(RateLimitPolicies.Login, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    context.HttpContext.Response.Headers[HeaderNames.RetryAfter] =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                IProblemDetailsService problems = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problems.TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = ProblemTitles.TooManyRequests,
                        Detail = ErrorMessages.Agent.RateLimited,
                        Extensions = { [ProblemExtensions.Code] = ErrorCodes.Agent.RateLimited }
                    }
                });
            };
        });
    }
}
