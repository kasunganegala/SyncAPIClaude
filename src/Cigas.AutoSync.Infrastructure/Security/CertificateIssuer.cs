using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cigas.AutoSync.Infrastructure.Logging;
using Microsoft.Extensions.Hosting;

namespace Cigas.AutoSync.Infrastructure.Security;

/// <summary>
/// Issues agent client certificates signed by the CIGAS agent CA. The subject CN is the
/// Office ID, so the gateway and Sync API can identify the office from the certificate.
/// </summary>
public interface IAgentCaProvider
{
    /// <summary>The CIGAS agent CA: used to sign agent certificates and to validate them.</summary>
    X509Certificate2 CaCertificate { get; }
}

internal sealed class CertificateIssuer : ICertificateIssuer, IAgentCaProvider, IDisposable
{
    private readonly EnrolmentSettings _settings;
    private readonly ISriLankaClock _clock;
    private readonly ILogger<CertificateIssuer> _logger;
    private readonly Lazy<X509Certificate2> _ca;

    public CertificateIssuer(IOptions<SyncApiConfigurations> options, ISriLankaClock clock, IHostEnvironment environment, ILogger<CertificateIssuer> logger)
    {
        _settings = options.Value.Enrolment;
        _clock = clock;
        _logger = logger;
        _ca = new Lazy<X509Certificate2>(() => LoadCa(environment.IsDevelopment()));
    }

    public X509Certificate2 CaCertificate => _ca.Value;

    public Task<IssuedCertificate> IssueAsync(string officeId, CancellationToken cancellationToken)
    {
        X509Certificate2 ca = _ca.Value;
        using RSA key = RSA.Create(CertificateConstants.RsaKeySize);

        var subject = new X500DistinguishedName($"{_settings.CertificateSubjectPrefix}{officeId}, {_settings.CertificateOrganization}");
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            [new Oid(CertificateConstants.ClientAuthenticationOid, CertificateConstants.ClientAuthenticationName)], true));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));

        // Backdated for agents whose clock is slow, but a certificate cannot start before the CA that signs it.
        DateTimeOffset notBefore = new DateTimeOffset(_clock.UtcNow).AddMinutes(-5);
        if (notBefore < ca.NotBefore)
        {
            notBefore = ca.NotBefore;
        }

        DateTimeOffset notAfter = notBefore.AddDays(_settings.CertificateValidityDays);
        if (notAfter > ca.NotAfter)
        {
            notAfter = ca.NotAfter;
        }

        byte[] serial = RandomNumberGenerator.GetBytes(CertificateConstants.SerialNumberBytes);
        serial[0] &= 0x7F;

        using X509Certificate2 signed = request.Create(ca, notBefore, notAfter, serial);
        using X509Certificate2 withKey = signed.CopyWithPrivateKey(key);

        string password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(CertificateConstants.PasswordBytes));
        byte[] pfx = withKey.Export(X509ContentType.Pkcs12, password);

        InfrastructureLog.CertificateIssued(_logger, signed.Thumbprint, officeId);

        return Task.FromResult(new IssuedCertificate(
            Convert.ToBase64String(pfx),
            password,
            signed.Thumbprint.ToUpperInvariant(),
            signed.SerialNumber,
            signed.NotAfter.ToUniversalTime(),
            PemEncoding.WriteString(CertificateConstants.PemCertificateLabel, ca.RawData)));
    }

    public void Dispose()
    {
        if (_ca.IsValueCreated)
        {
            _ca.Value.Dispose();
        }
    }

    private X509Certificate2 LoadCa(bool isDevelopment)
    {
        if (!string.IsNullOrWhiteSpace(_settings.CaCertificatePath))
        {
            return X509CertificateLoader.LoadPkcs12FromFile(_settings.CaCertificatePath, _settings.CaCertificatePassword,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);
        }

        if (!(isDevelopment && _settings.AllowDevelopmentCa))
        {
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                ErrorMessages.General.MissingSetting, nameof(EnrolmentSettings.CaCertificatePath)));
        }

        string path = Path.GetFullPath(_settings.DevelopmentCaPath);
        if (File.Exists(path))
        {
            return X509CertificateLoader.LoadPkcs12FromFile(path, null, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);
        }

        InfrastructureLog.DevelopmentCaCreated(_logger, path);
        using RSA key = RSA.Create(CertificateConstants.RsaKeySize);
        var request = new CertificateRequest(CertificateConstants.DevelopmentCaSubject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        DateTimeOffset now = DateTimeOffset.UtcNow;
        X509Certificate2 created = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(CertificateConstants.DevelopmentCaValidityYears));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, created.Export(X509ContentType.Pkcs12));
        return created;
    }
}
