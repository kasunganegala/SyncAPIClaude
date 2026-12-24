using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cigas.AutoSync.Infrastructure.Security;

namespace Cigas.AutoSync.AgentGateway.Security;

/// <summary>Server certificate of the gateway and validation of agent certificates against the CIGAS agent CA.</summary>
internal static partial class GatewayCertificates
{
    public static X509Certificate2 LoadServerCertificate(AgentGatewaySettings settings, bool isDevelopment, ILogger logger)
    {
        if (!string.IsNullOrWhiteSpace(settings.ServerCertificatePath))
        {
            return X509CertificateLoader.LoadPkcs12FromFile(settings.ServerCertificatePath, settings.ServerCertificatePassword);
        }

        if (!isDevelopment)
        {
            throw new InvalidOperationException(GatewayErrorMessages.MissingServerCertificate);
        }

        LogDevelopmentCertificate(logger);
        using RSA key = RSA.Create(GatewayDefaults.DevelopmentServerKeySize);
        var request = new CertificateRequest(GatewayDefaults.DevelopmentServerSubject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            [new Oid(GatewayDefaults.ServerAuthenticationOid, GatewayDefaults.ServerAuthenticationName)], false));
        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName(GatewayDefaults.Localhost);
        request.CertificateExtensions.Add(san.Build());
        DateTimeOffset now = DateTimeOffset.UtcNow;
        using X509Certificate2 created = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(GatewayDefaults.DevelopmentServerValidityDays));
        return X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pkcs12), null);
    }

    /// <summary>Accepts only certificates issued by the CIGAS agent CA (the registry check follows in the connection handler).</summary>
    public static bool ValidateAgentCertificate(X509Certificate2 certificate, IAgentCaProvider caProvider)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(caProvider.CaCertificate);
        // Agents are revoked in sync.agent_registry; the issued certificates name no revocation list to check.
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
        return chain.Build(certificate);
    }

    public static RemoteCertificateValidationCallback AcceptAnyClientCertificate => (_, _, _, _) => true;

    [LoggerMessage(EventId = 6500, Level = LogLevel.Warning, Message = GatewayLogMessages.DevelopmentServerCertificate)]
    private static partial void LogDevelopmentCertificate(ILogger logger);
}
