using Cigas.AutoSync.Domain.Common;

namespace Cigas.AutoSync.Domain.Errors;

public static class AgentErrors
{
    public static readonly Error CertificateMissing =
        Error.Unauthorized(ErrorCodes.Agent.CertificateMissing, ErrorMessages.Agent.CertificateMissing);

    public static readonly Error CertificateUnknown =
        Error.Unauthorized(ErrorCodes.Agent.CertificateUnknown, ErrorMessages.Agent.CertificateUnknown);

    public static readonly Error CertificateExpired =
        Error.Unauthorized(ErrorCodes.Agent.CertificateExpired, ErrorMessages.Agent.CertificateExpired);

    public static readonly Error RateLimited =
        Error.TooManyRequests(ErrorCodes.Agent.RateLimited, ErrorMessages.Agent.RateLimited);

    public static Error NotFound(string officeId) =>
        Error.NotFound(ErrorCodes.Agent.NotFound, ErrorFormat.With(ErrorMessages.Agent.NotFound, officeId));

    public static Error Revoked(string officeId) =>
        Error.Forbidden(ErrorCodes.Agent.Revoked, ErrorFormat.With(ErrorMessages.Agent.Revoked, officeId));

    public static Error Inactive(string officeId) =>
        Error.Forbidden(ErrorCodes.Agent.Inactive, ErrorFormat.With(ErrorMessages.Agent.Inactive, officeId));

    public static Error OfficeMismatch(string officeId) =>
        Error.Forbidden(ErrorCodes.Agent.OfficeMismatch, ErrorFormat.With(ErrorMessages.Agent.OfficeMismatch, officeId));

    public static Error NotConnected(string officeId) =>
        Error.Conflict(ErrorCodes.Agent.NotConnected, ErrorFormat.With(ErrorMessages.Agent.NotConnected, officeId));

    public static Error PingTimeout(string officeId, int seconds) =>
        Error.Timeout(ErrorCodes.Agent.PingTimeout, ErrorFormat.With(ErrorMessages.Agent.PingTimeout, officeId, seconds));
}
