using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Cigas.AutoSync.WebApi.OpenApi;

/// <summary>
/// Shows in the OpenAPI document how to authenticate on each endpoint: agent certificate, login cookie or neither.
/// The answer is read from the endpoint's own authorisation policies, so it cannot drift from what the API enforces.
/// </summary>
internal sealed class AuthenticationTransformer(
    IAuthorizationPolicyProvider policyProvider,
    IOptions<SyncApiConfigurations> options) : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    /// <summary>Describes the two authentication methods.</summary>
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.AddComponent<IOpenApiSecurityScheme>(AuthenticationSchemes.AgentCertificate, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.MutualTLS,
            Description = AuthenticationDescriptions.AgentCertificateScheme
        });
        document.AddComponent<IOpenApiSecurityScheme>(AuthenticationSchemes.DashboardCookie, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = options.Value.Dashboard.CookieName,
            Description = AuthenticationDescriptions.DashboardCookieScheme
        });
        return Task.CompletedTask;
    }

    /// <summary>Adds the endpoint's authentication method to its security requirements and to the end of its description.</summary>
    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        string? scheme = await GetSchemeAsync(context.Description.ActionDescriptor.EndpointMetadata);
        if (scheme is not null)
        {
            operation.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(scheme, context.Document)] = [] }];
        }

        string authentication = scheme switch
        {
            null => AuthenticationDescriptions.None,
            AuthenticationSchemes.AgentCertificate => AuthenticationDescriptions.AgentCertificate,
            AuthenticationSchemes.DashboardCookie => AuthenticationDescriptions.DashboardCookie,
            _ => scheme
        };
        operation.Description = $"{operation.Description}\n\n{authentication}".TrimStart();
    }

    /// <summary>The scheme the endpoint's policies use, or null when it can be called without signing in.</summary>
    private async Task<string?> GetSchemeAsync(IList<object> metadata)
    {
        if (metadata.OfType<IAllowAnonymous>().Any())
        {
            return null;
        }

        AuthorizationPolicy? policy = await AuthorizationPolicy.CombineAsync(policyProvider, metadata.OfType<IAuthorizeData>());

        // A policy that names no scheme uses the default one, the dashboard cookie.
        return policy is null ? null : policy.AuthenticationSchemes.FirstOrDefault() ?? AuthenticationSchemes.DashboardCookie;
    }
}
