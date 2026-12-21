using Cigas.AutoSync.AgentGateway;
using Cigas.AutoSync.AgentGateway.Endpoints;
using Cigas.AutoSync.Application;
using Cigas.AutoSync.Infrastructure;
using Cigas.AutoSync.Infrastructure.Configuration;
using Cigas.AutoSync.Infrastructure.Constants;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

// Environment-specific values (database login, certificates, ports, node name, logging) come from .env.
EnvironmentFile.Load();

// The Agent Gateway runs as its own Windows service (Kestrel connection handler), not in IIS,
// because IIS recycles and idles application pools (SAD 6.9.7).
WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
builder.Configuration.AddEnvironmentFileSettings();

builder.Host.UseSerilog((context, services, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services
    .AddApplication(builder.Configuration)
    .AddInfrastructure(builder.Configuration)
    .AddAgentGateway();

builder.WebHost.ConfigureGatewayListeners(builder.Configuration, builder.Environment.IsDevelopment());

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.MapGatewayInternalEndpoints();
app.MapHealthChecks(GatewayRoutes.HealthReady, new HealthCheckOptions { Predicate = check => check.Tags.Contains(HealthCheckTags.Ready) });
app.MapHealthChecks(GatewayRoutes.HealthLive, new HealthCheckOptions { Predicate = _ => false });

await app.RunAsync();
