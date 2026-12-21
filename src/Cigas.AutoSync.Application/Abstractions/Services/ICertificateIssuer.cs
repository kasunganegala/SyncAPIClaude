namespace Cigas.AutoSync.Application.Abstractions.Services;

/// <summary>Issues agent client certificates at enrolment (SAD 6.10).</summary>
public interface ICertificateIssuer
{
    Task<IssuedCertificate> IssueAsync(string officeId, CancellationToken cancellationToken);
}

/// <param name="PfxBase64">PKCS#12 bundle with the private key, base64 encoded.</param>
/// <param name="PfxPassword">One-time password that protects the bundle.</param>
public sealed record IssuedCertificate(
    string PfxBase64,
    string PfxPassword,
    string Thumbprint,
    string SerialNumber,
    DateTime NotAfterUtc,
    string CaCertificatePem);
