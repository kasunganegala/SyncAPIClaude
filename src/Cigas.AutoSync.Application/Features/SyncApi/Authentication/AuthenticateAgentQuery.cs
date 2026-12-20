namespace Cigas.AutoSync.Application.Features.SyncApi.Authentication;

/// <summary>Finds the agent that owns a client certificate (SAD 6.6.2 step 1).</summary>
public sealed record AuthenticateAgentQuery(string Thumbprint) : IQuery<AgentIdentity>;

public sealed record AgentIdentity(string OfficeId, string? HeadOfficeId, string OfficeType, string Status, DateTime? CertificateExpiresAt);

internal sealed class AuthenticateAgentQueryHandler(IStagingDbContext db, ISriLankaClock clock)
    : IQueryHandler<AuthenticateAgentQuery, AgentIdentity>
{
    public async Task<Result<AgentIdentity>> Handle(AuthenticateAgentQuery query, CancellationToken cancellationToken)
    {
        string thumbprint = query.Thumbprint.ToUpperInvariant();
        AgentIdentity? identity = await db.AgentRegistries.AsNoTracking()
            .Where(a => a.CertThumbprint == thumbprint)
            .Select(a => new AgentIdentity(a.OfficeId, a.HeadOfficeId, a.OfficeType, a.Status, a.CertExpiresAt))
            .FirstOrDefaultAsync(cancellationToken);

        if (identity is null)
        {
            return AgentErrors.CertificateUnknown;
        }

        if (identity.CertificateExpiresAt is not null && identity.CertificateExpiresAt < clock.UtcNow)
        {
            return AgentErrors.CertificateExpired;
        }

        return identity;
    }
}
