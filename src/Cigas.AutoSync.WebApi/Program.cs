using Cigas.AutoSync.Application;
using Cigas.AutoSync.Infrastructure;
using Cigas.AutoSync.Infrastructure.Configuration;
using Cigas.AutoSync.Infrastructure.Constants;
using Cigas.AutoSync.WebApi;
using Cigas.AutoSync.WebApi.Endpoints;
using Cigas.AutoSync.WebApi.Hubs;
using Cigas.AutoSync.WebApi.Middleware;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

// Environment-specific values (database login, certificates, gateway nodes, logging) come from .env.
EnvironmentFile.Load();

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentFileSettings().AddAllowedHosts();

builder.Host.UseSerilog((context, services, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.WebHost.AllowClientCertificates();

builder.Services
    .AddApplication(builder.Configuration)
    .AddInfrastructure(builder.Configuration)
    .AddInfrastructureBackgroundJobs()
    .AddPresentation(builder.Configuration);

WebApplication app = builder.Build();

app.UseMiddleware<RequestCorrelationMiddleware>();
app.UseSerilogRequestLogging(options => options.MessageTemplate = WebApiLogMessages.RequestLogTemplate);
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapApiReference();
}

if (app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<SyncApiConfigurations>>().Value.AgentAuthentication.AllowForwardedCertificate)
{
    app.UseCertificateForwarding();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<IdentityLogContextMiddleware>();
app.UseRateLimiter();
app.UseRequestTimeouts();

app.MapSyncApiEndpoints();
app.MapConfigManagerEndpoints();
app.MapDashboardEndpoints();
app.MapHub<DashboardHub>(DashboardHub.Route);

// GET /health is used by the load balancer to remove unhealthy instances.
app.MapHealthChecks(HealthReadyRoute, new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(HealthCheckTags.Ready),
    ResponseWriter = HealthResponseWriter.WriteAsync
}).AllowAnonymous();
app.MapHealthChecks(HealthLiveRoute, new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = HealthResponseWriter.WriteAsync
}).AllowAnonymous();

await app.RunAsync();

/// <summary>Entry point, visible to test projects.</summary>
public partial class Program
{
    private const string HealthReadyRoute = "/health";
    private const string HealthLiveRoute = "/health/live";
}
