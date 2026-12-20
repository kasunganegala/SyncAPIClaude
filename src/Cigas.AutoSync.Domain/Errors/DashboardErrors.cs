using Cigas.AutoSync.Domain.Common;

namespace Cigas.AutoSync.Domain.Errors;

public static class DashboardErrors
{
    public static readonly Error InvalidCredentials =
        Error.Unauthorized(ErrorCodes.Dashboard.InvalidCredentials, ErrorMessages.Dashboard.InvalidCredentials);

    public static readonly Error AccountDisabled =
        Error.Forbidden(ErrorCodes.Dashboard.AccountDisabled, ErrorMessages.Dashboard.AccountDisabled);

    public static readonly Error NotAuthenticated =
        Error.Unauthorized(ErrorCodes.Dashboard.NotAuthenticated, ErrorMessages.Dashboard.NotAuthenticated);

    public static Error AccountLocked(DateTimeOffset until) =>
        Error.Forbidden(ErrorCodes.Dashboard.AccountLocked, ErrorFormat.With(ErrorMessages.Dashboard.AccountLocked, until.ToString("yyyy-MM-dd HH:mm zzz", System.Globalization.CultureInfo.InvariantCulture)));

    public static Error ActionNotAllowed(string action, string officeId, string reason) =>
        Error.Conflict(ErrorCodes.Dashboard.ActionNotAllowed, ErrorFormat.With(ErrorMessages.Dashboard.ActionNotAllowed, action, officeId, reason));

    public static Error BulkLimitExceeded(int limit) =>
        Error.Validation(ErrorCodes.Dashboard.BulkLimitExceeded, ErrorFormat.With(ErrorMessages.Dashboard.BulkLimitExceeded, limit));

    public static Error OfficeOutOfScope(string officeId) =>
        Error.Forbidden(ErrorCodes.Dashboard.OfficeOutOfScope, ErrorFormat.With(ErrorMessages.Dashboard.OfficeOutOfScope, officeId));

    public static Error NoReceivedBatch(string officeId) =>
        Error.NotFound(ErrorCodes.Dashboard.NoReceivedBatch, ErrorFormat.With(ErrorMessages.Dashboard.NoReceivedBatch, officeId));
}
