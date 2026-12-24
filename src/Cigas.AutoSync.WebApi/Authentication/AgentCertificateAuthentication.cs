using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using Cigas.AutoSync.Application.Features.SyncApi.Authentication;
using Cigas.AutoSync.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.Certificate;

namespace Cigas.AutoSync.WebApi.Authentication;

/// <summary>
/// Agent authentication: validates the client certificate against the CIGAS agent CA
/// and finds the Office ID in the agent registry by certificate thumbprint. Revoked agents are authenticated
/// but fail the ActiveAgent policy (403).
/// </summary>
internal static partial class AgentCertificateAuthentication
{
    public static void Configure(CertificateAuthenticationOptions options)
    {
        options.AllowedCertificateTypes = CertificateTypes.Chained;
        options.ValidateCertificateUse = true;
        options.ValidateValidityPeriod = true;
        // Agents are revoked in sync.agent_registry. The issued certificates name no revocation list, so an online
        // check could never succeed and would reject every agent.
        options.RevocationMode = X509RevocationMode.NoCheck;
        options.ChainTrustValidationMode = X509ChainTrustMode.CustomRootTrust;
        options.Events = new CertificateAuthenticationEvents
        {
            OnCertificateValidated = OnCertificateValidatedAsync,
            OnAuthenticationFailed = context =>
            {
                context.Fail(context.Exception);
                return Task.CompletedTask;
            }
        };
    }

    /// <summary>Trusts the CIGAS agent CA (configured file, or the development CA).</summary>
    public static void TrustAgentCa(CertificateAuthenticationOptions options, IAgentCaProvider caProvider) =>
        options.CustomTrustStore.Add(caProvider.CaCertificate);

    private static async Task OnCertificateValidatedAsync(CertificateValidatedContext context)
    {
        IServiceProvider services = context.HttpContext.RequestServices;
        var handler = services.GetRequiredService<IQueryHandler<AuthenticateAgentQuery, AgentIdentity>>();
        string thumbprint = context.ClientCertificate.Thumbprint;

        Result<AgentIdentity> identity = await handler.Handle(new AuthenticateAgentQuery(thumbprint), context.HttpContext.RequestAborted);
        if (identity.IsFailure)
        {
            LogRejected(services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AgentCertificateAuthentication)), thumbprint, identity.Error.Code);
            context.Fail(identity.Error.Description);
            return;
        }

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, identity.Value.OfficeId, ClaimValueTypes.String, context.Options.ClaimsIssuer),
            new(ClaimTypes.Name, identity.Value.OfficeId, ClaimValueTypes.String, context.Options.ClaimsIssuer),
            new(ClaimNames.OfficeId, identity.Value.OfficeId, ClaimValueTypes.String, context.Options.ClaimsIssuer),
            new(ClaimNames.HeadOfficeId, identity.Value.HeadOfficeId ?? string.Empty, ClaimValueTypes.String, context.Options.ClaimsIssuer),
            new(ClaimNames.AgentStatus, identity.Value.Status, ClaimValueTypes.String, context.Options.ClaimsIssuer)
        ];

        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(claims, context.Scheme.Name));
        context.Success();
    }

    [LoggerMessage(EventId = 5100, Level = LogLevel.Warning, Message = WebApiLogMessages.AgentAuthenticationFailed)]
    private static partial void LogRejected(ILogger logger, string thumbprint, string reason);
}
