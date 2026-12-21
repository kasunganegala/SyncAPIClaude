using Cigas.AutoSync.Domain.Common;

namespace Cigas.AutoSync.Domain.Errors;

public static class GeneralErrors
{
    public static readonly Error Unavailable = Error.Unavailable(ErrorCodes.General.Unavailable, ErrorMessages.General.Unavailable);

    public static readonly Error Timeout = Error.Timeout(ErrorCodes.General.Timeout, ErrorMessages.General.Timeout);

    public static Error Validation(string field, string message) =>
        new ValidationError(new Dictionary<string, string[]> { [field] = [message] });
}
