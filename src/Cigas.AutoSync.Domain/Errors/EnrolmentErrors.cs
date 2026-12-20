using Cigas.AutoSync.Domain.Common;

namespace Cigas.AutoSync.Domain.Errors;

public static class EnrolmentErrors
{
    public static readonly Error CodeInvalid = Error.Unauthorized(ErrorCodes.Enrolment.CodeInvalid, ErrorMessages.Enrolment.CodeInvalid);

    public static readonly Error CodeExpired = Error.Unauthorized(ErrorCodes.Enrolment.CodeExpired, ErrorMessages.Enrolment.CodeExpired);

    public static readonly Error CodeUsed = Error.Conflict(ErrorCodes.Enrolment.CodeUsed, ErrorMessages.Enrolment.CodeUsed);

    public static readonly Error OfficeMismatch = Error.Forbidden(ErrorCodes.Enrolment.OfficeMismatch, ErrorMessages.Enrolment.OfficeMismatch);
}
