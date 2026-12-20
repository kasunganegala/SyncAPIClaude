using Cigas.AutoSync.Domain.Common;

namespace Cigas.AutoSync.Domain.Errors;

public static class ConfigErrors
{
    public static readonly Error GlobalNotFound = Error.NotFound(ErrorCodes.Config.GlobalNotFound, ErrorMessages.Config.GlobalNotFound);

    public static Error OverrideNotFound(string officeId) =>
        Error.NotFound(ErrorCodes.Config.OverrideNotFound, ErrorFormat.With(ErrorMessages.Config.OverrideNotFound, officeId));

    public static Error InvalidOverride(string setting) =>
        Error.Validation(ErrorCodes.Config.InvalidOverride, ErrorFormat.With(ErrorMessages.Config.InvalidOverride, setting));
}
