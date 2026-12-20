using System.Security.Cryptography;
using System.Text;
using Cigas.AutoSync.Application.Logging;
using Cigas.AutoSync.Application.Services;

namespace Cigas.AutoSync.Application.Features.SyncApi.Enrolment;

internal sealed class EnrolAgentCommandHandler(
    IStagingDbContext db,
    ICertificateIssuer certificateIssuer,
    IAgentStatusTracker statusTracker,
    ISriLankaClock clock,
    IRequestContext request,
    ILogger<EnrolAgentCommandHandler> logger)
    : ICommandHandler<EnrolAgentCommand, EnrolAgentResponse>
{
    public async Task<Result<EnrolAgentResponse>> Handle(EnrolAgentCommand command, CancellationToken cancellationToken)
    {
        string codeHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(command.EnrolmentCode.Trim())));
        DateTime now = clock.UtcNow;

        EnrolmentCode? code = await db.EnrolmentCodes.FirstOrDefaultAsync(c => c.CodeHash == codeHash, cancellationToken);
        Error? error = code switch
        {
            null => EnrolmentErrors.CodeInvalid,
            { UsedAt: not null } => EnrolmentErrors.CodeUsed,
            _ when code.ExpiresAt <= now => EnrolmentErrors.CodeExpired,
            _ when !string.Equals(code.OfficeId, command.OfficeId, StringComparison.Ordinal) => EnrolmentErrors.OfficeMismatch,
            _ => null
        };

        if (error is not null)
        {
            ApplicationLog.EnrolmentFailed(logger, command.OfficeId, error.Code);
            return error;
        }

        AgentRegistry? agent = await db.AgentRegistries.FirstOrDefaultAsync(a => a.OfficeId == command.OfficeId, cancellationToken);
        if (agent is null)
        {
            return AgentErrors.NotFound(command.OfficeId);
        }

        IssuedCertificate certificate = await certificateIssuer.IssueAsync(command.OfficeId, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        string? previousThumbprint = agent.CertThumbprint;
        agent.CertThumbprint = certificate.Thumbprint;
        agent.CertSerialNumber = certificate.SerialNumber;
        agent.CertExpiresAt = certificate.NotAfterUtc;
        agent.Status = AgentRegistryStatuses.Active;
        agent.EnrolledAt = now;
        agent.RevokedAt = null;
        agent.RevokedBy = null;
        agent.AgentVersion = command.AgentVersion ?? agent.AgentVersion;
        agent.LastRemoteIp = request.RemoteIp;
        agent.UpdatedAt = now;

        code!.UsedAt = now;
        code.UsedFromIp = request.RemoteIp;

        AgentStatusCurrent status = await statusTracker.GetOrAddStatusAsync(command.OfficeId, cancellationToken);
        status.AgentVersion = agent.AgentVersion;
        status.UpdatedAt = now;

        db.AddSyncLog(now, SyncLogLevels.Info, SyncLogEvents.AgentEnrolled, command.OfficeId, certificate.Thumbprint, request.RequestId);
        db.AddAudit(now, code.CreatedBy, AuditActions.AgentEnrolled, AuditTargetTypes.Agent, command.OfficeId, command.OfficeId,
            new { thumbprint = previousThumbprint }, new { thumbprint = certificate.Thumbprint, expiresAt = certificate.NotAfterUtc },
            null, AuditResults.Success, request);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        ApplicationLog.AgentEnrolled(logger, command.OfficeId, certificate.Thumbprint, certificate.NotAfterUtc);

        return new EnrolAgentResponse(
            command.OfficeId,
            certificate.PfxBase64,
            certificate.PfxPassword,
            certificate.Thumbprint,
            clock.ToLocal(certificate.NotAfterUtc),
            certificate.CaCertificatePem);
    }
}
