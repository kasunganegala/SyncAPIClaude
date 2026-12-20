using Cigas.AutoSync.Domain.Common;

namespace Cigas.AutoSync.Domain.Errors;

public static class CommandErrors
{
    public static readonly Error NoTargets = Error.Validation(ErrorCodes.Command.NoTargets, ErrorMessages.Command.NoTargets);

    public static Error NotFound(Guid commandId) =>
        Error.NotFound(ErrorCodes.Command.NotFound, ErrorFormat.With(ErrorMessages.Command.NotFound, commandId));

    public static Error NotAllowed(string type) =>
        Error.Forbidden(ErrorCodes.Command.NotAllowed, ErrorFormat.With(ErrorMessages.Command.NotAllowed, type));
}
