using FluentValidation;

namespace Cigas.AutoSync.Application.Features.SyncApi.Enrolment;

/// <summary>POST /api/v1/enrol: one-time agent registration with an enrolment code (SAD 6.6.1, 10.7).</summary>
public sealed record EnrolAgentCommand(string OfficeId, string EnrolmentCode, string? AgentVersion) : ICommand<EnrolAgentResponse>;

/// <param name="CertificatePfxBase64">Client certificate and private key (PKCS#12), base64.</param>
/// <param name="CertificatePassword">Password of the PKCS#12 bundle.</param>
/// <param name="CaCertificatePem">CIGAS CA certificate the agent pins.</param>
public sealed record EnrolAgentResponse(
    string OfficeId,
    string CertificatePfxBase64,
    string CertificatePassword,
    string Thumbprint,
    DateTimeOffset ExpiresAt,
    string CaCertificatePem);

internal sealed class EnrolAgentCommandValidator : AbstractValidator<EnrolAgentCommand>
{
    public EnrolAgentCommandValidator()
    {
        RuleFor(c => c.OfficeId).NotEmpty().WithMessage(ErrorMessages.General.Required)
            .MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
        RuleFor(c => c.EnrolmentCode).NotEmpty().WithMessage(ErrorMessages.General.Required)
            .MaximumLength(100).WithMessage(ErrorMessages.General.MaxLength);
        RuleFor(c => c.AgentVersion).MaximumLength(20).WithMessage(ErrorMessages.General.MaxLength);
    }
}
