using Cigas.AutoSync.Application;
using Cigas.AutoSync.Infrastructure;
using Cigas.AutoSync.Infrastructure.Constants;
using Cigas.AutoSync.WebApi;
using Cigas.AutoSync.WebApi.Endpoints;
using Cigas.AutoSync.WebApi.Hubs;
using Cigas.AutoSync.WebApi.Middleware;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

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
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint(ApiRoutes.Swagger.Endpoint, ApiRoutes.Swagger.Title));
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
app.MapDashboardAuthEndpoints();
app.MapDashboardEndpoints();
app.MapHub<DashboardHub>(ApiRoutes.Hubs.Dashboard);

// GET /health is used by the load balancer to remove unhealthy instances (SAD 10.5).
app.MapHealthChecks(ApiRoutes.Health.Ready, new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(HealthCheckTags.Ready),
    ResponseWriter = HealthResponseWriter.WriteAsync
}).AllowAnonymous();
app.MapHealthChecks(ApiRoutes.Health.Live, new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = HealthResponseWriter.WriteAsync
}).AllowAnonymous();

await app.RunAsync();

/// <summary>Entry point, visible to test projects.</summary>
public partial class Program;
