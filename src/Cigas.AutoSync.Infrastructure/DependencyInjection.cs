using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using Cigas.AutoSync.Infrastructure.BackgroundJobs;
using Cigas.AutoSync.Infrastructure.Context;
using Cigas.AutoSync.Infrastructure.Gateway;
using Cigas.AutoSync.Infrastructure.HealthChecks;
using Cigas.AutoSync.Infrastructure.Notifications;
using Cigas.AutoSync.Infrastructure.Persistence;
using Cigas.AutoSync.Infrastructure.Security;
using Cigas.AutoSync.Infrastructure.Time;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Cigas.AutoSync.Infrastructure;

/// <summary>Registers the Infrastructure layer: staging DB (EF Core + Npgsql), clock, security, gateway client and notifications.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString(ConnectionStringNames.StagingDb)
            ?? throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
                ErrorMessages.General.MissingConnectionString, ConnectionStringNames.StagingDb));

        // One shared data source (connection pool) for EF Core, LISTEN/NOTIFY and the background jobs.
        // AddNpgsqlDataSource ships in Npgsql itself from 11.0 (it was Npgsql.DependencyInjection before):
        // it registers a singleton that the container disposes and that logs through the app's ILoggerFactory.
        services.AddNpgsqlDataSource(connectionString);
        services.AddDbContext<StagingDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<IStagingDbContext>(provider => provider.GetRequiredService<StagingDbContext>());
        services.AddScoped<IStatisticsReader, StatisticsReader>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ISriLankaClock, SriLankaClock>();
        services.AddSingleton<IPasswordHasher, PasswordHasherService>();
        services.AddSingleton<CertificateIssuer>();
        services.AddSingleton<ICertificateIssuer>(provider => provider.GetRequiredService<CertificateIssuer>());
        services.AddSingleton<IAgentCaProvider>(provider => provider.GetRequiredService<CertificateIssuer>());
        services.AddSingleton<IBackgroundJobMonitor, BackgroundJobMonitor>();
        services.AddScoped<IDashboardNotifier, PostgresDashboardNotifier>();

        // Defaults for work outside an HTTP request; the Web API replaces these with HTTP-based ones.
        services.TryAddScoped<IRequestContext, SystemRequestContext>();
        services.TryAddScoped<IUserContext, SystemUserContext>();

        services.AddHttpClient(HttpClientNames.AgentGateway)
            .ConfigurePrimaryHttpMessageHandler(provider => CreateGatewayHandler(provider.GetRequiredService<IOptions<SyncApiConfigurations>>().Value.AgentGateway));
        services.AddScoped<IAgentGatewayClient, AgentGatewayHttpClient>();

        services.AddHealthChecks()
            .AddNpgSql(connectionString, name: HealthCheckNames.StagingDb, tags: [HealthCheckTags.Ready])
            .AddDbContextCheck<StagingDbContext>(HealthCheckNames.StagingDbContext, tags: [HealthCheckTags.Ready]);

        return services;
    }

    /// <summary>Background jobs that run in the Web API: command dispatcher, status rules and the dashboard event listener.</summary>
    public static IServiceCollection AddInfrastructureBackgroundJobs(this IServiceCollection services)
    {
        services.AddHostedService<CommandDispatcherJob>();
        services.AddHostedService<StatusRulesJob>();
        services.AddHostedService<DashboardEventListener>();

        services.AddHealthChecks()
            .AddCheck<BackgroundJobsHealthCheck>(HealthCheckNames.BackgroundJobs, HealthStatus.Degraded, [HealthCheckTags.Ready])
            .AddCheck<AgentGatewayHealthCheck>(HealthCheckNames.AgentGateway, HealthStatus.Degraded, [HealthCheckTags.Ready]);

        return services;
    }

    private static SocketsHttpHandler CreateGatewayHandler(AgentGatewaySettings settings)
    {
        var handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) };
        if (!string.IsNullOrWhiteSpace(settings.ServiceCertificatePath))
        {
            // The Configuration Manager calls the gateway with its service certificate (SAD 6.10).
            handler.SslOptions.ClientCertificates =
            [
                X509CertificateLoader.LoadPkcs12FromFile(settings.ServiceCertificatePath, settings.ServiceCertificatePassword)
            ];
        }

        return handler;
    }
}
