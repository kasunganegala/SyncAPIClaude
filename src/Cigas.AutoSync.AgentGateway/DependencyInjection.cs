using Microsoft.AspNetCore.Connections;
using System.Security.Authentication;
using Cigas.AutoSync.AgentGateway.Connections;
using Cigas.AutoSync.AgentGateway.Jobs;
using Cigas.AutoSync.AgentGateway.Security;
using Cigas.AutoSync.Infrastructure.Security;
using Microsoft.AspNetCore.Server.Kestrel.Https;

namespace Cigas.AutoSync.AgentGateway;

/// <summary>Registers the Agent Gateway host: connection handler, session registry, background jobs and Kestrel listeners.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddAgentGateway(this IServiceCollection services)
    {
        services.AddSingleton<AgentSessionRegistry>();
        services.AddSingleton<AgentConnectionHandler>();
        services.AddScoped<ServiceCallerFilter>();
        services.AddHostedService<GatewayNodeLifetimeService>();
        services.AddHostedService<SilentConnectionSweeper>();
        services.AddHostedService<LastSeenFlushService>();
        services.AddProblemDetails();
        services.AddWindowsService(options => options.ServiceName = ServiceSettingsNames.ServiceName);
        return services;
    }

    /// <summary>
    /// Agent port (443 in production): TLS 1.2+, client certificate required and validated against the CIGAS CA,
    /// then the command channel connection handler. Internal port: HTTP API for the Configuration Manager.
    /// </summary>
    public static IWebHostBuilder ConfigureGatewayListeners(this IWebHostBuilder webHost, IConfiguration configuration, bool isDevelopment)
    {
        SyncApiConfigurations settings = configuration.GetSection(SyncApiConfigurations.SectionName).Get<SyncApiConfigurations>() ?? new();
        AgentGatewaySettings gateway = settings.AgentGateway;

        return webHost.ConfigureKestrel(kestrel =>
        {
            ILogger logger = kestrel.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DependencyInjection));
            var caProvider = kestrel.ApplicationServices.GetRequiredService<IAgentCaProvider>();
            var serverCertificate = GatewayCertificates.LoadServerCertificate(gateway, isDevelopment, logger);

            kestrel.ListenAnyIP(gateway.AgentPort, listen =>
            {
                listen.UseHttps(new HttpsConnectionAdapterOptions
                {
                    ServerCertificate = serverCertificate,
                    SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                    ClientCertificateMode = ClientCertificateMode.RequireCertificate,
                    ClientCertificateValidation = (certificate, _, _) =>
                        GatewayCertificates.ValidateAgentCertificate(certificate, caProvider, settings.AgentAuthentication.CheckRevocation),
                    HandshakeTimeout = TimeSpan.FromSeconds(gateway.HelloTimeoutSeconds)
                });
                listen.UseConnectionHandler<AgentConnectionHandler>();
            });

            kestrel.ListenAnyIP(gateway.InternalPort, listen =>
            {
                if (gateway.RequireServiceCertificate)
                {
                    listen.UseHttps(new HttpsConnectionAdapterOptions
                    {
                        ServerCertificate = serverCertificate,
                        SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                        ClientCertificateMode = ClientCertificateMode.RequireCertificate,
                        ClientCertificateValidation = (_, _, _) => true
                    });
                }
            });
        });
    }
}
