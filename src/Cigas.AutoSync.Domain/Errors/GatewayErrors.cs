using Cigas.AutoSync.Domain.Common;

namespace Cigas.AutoSync.Domain.Errors;

public static class GatewayErrors
{
    public static readonly Error HelloRequired = Error.Validation(ErrorCodes.Gateway.HelloRequired, ErrorMessages.Gateway.HelloRequired);

    public static Error NodeUnavailable(string node) =>
        Error.Unavailable(ErrorCodes.Gateway.NodeUnavailable, ErrorFormat.With(ErrorMessages.Gateway.NodeUnavailable, node));

    public static Error ReplyTimeout(string officeId, Guid commandId) =>
        Error.Timeout(ErrorCodes.Gateway.ReplyTimeout, ErrorFormat.With(ErrorMessages.Gateway.ReplyTimeout, officeId, commandId));

    public static Error MessageTooLarge(int limit) =>
        Error.Validation(ErrorCodes.Gateway.MessageTooLarge, ErrorFormat.With(ErrorMessages.Gateway.MessageTooLarge, limit));

    public static Error UnknownMessageType(string type) =>
        Error.Validation(ErrorCodes.Gateway.UnknownMessageType, ErrorFormat.With(ErrorMessages.Gateway.UnknownMessageType, type));
}
