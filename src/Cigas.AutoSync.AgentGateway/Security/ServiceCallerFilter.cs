using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Cigas.AutoSync.Infrastructure.Constants;

namespace Cigas.AutoSync.AgentGateway.Security;

/// <summary>
/// Protects the internal endpoint: only the Configuration Manager may call it, with its service certificate
/// (SAD 6.9.2, 6.10). In development a shared key can be used instead.
/// </summary>
internal sealed class ServiceCallerFilter(IOptions<SyncApiConfigurations> options) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        AgentGatewaySettings settings = options.Value.AgentGateway;
        HttpContext http = context.HttpContext;

        if (settings.RequireServiceCertificate)
        {
            X509Certificate2? certificate = await http.Connection.GetClientCertificateAsync(http.RequestAborted);
            bool allowed = certificate is not null && settings.AllowedServiceThumbprints
                .Any(t => string.Equals(t, certificate.Thumbprint, StringComparison.OrdinalIgnoreCase));
            return allowed
                ? await next(context)
                : TypedResults.Problem(GatewayErrorMessages.ServiceCertificateRequired, statusCode: StatusCodes.Status403Forbidden,
                    extensions: new Dictionary<string, object?> { ["code"] = GatewayErrorMessages.ServiceCertificateCode });
        }

        string? key = http.Request.Headers[GatewayHttp.ApiKeyHeader];
        bool keyMatches = !string.IsNullOrEmpty(settings.InternalApiKey) && key is not null
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(settings.InternalApiKey));
        return keyMatches
            ? await next(context)
            : TypedResults.Problem(GatewayErrorMessages.ApiKeyInvalid, statusCode: StatusCodes.Status401Unauthorized,
                extensions: new Dictionary<string, object?> { ["code"] = GatewayErrorMessages.ApiKeyCode });
    }
}
