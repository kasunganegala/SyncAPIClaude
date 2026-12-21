namespace Cigas.AutoSync.Domain.Common;

/// <summary>
/// Category of an <see cref="Error"/>. The Web API maps each category to an HTTP status code.
/// </summary>
public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Unauthorized = 4,
    Forbidden = 5,
    PayloadTooLarge = 6,
    TooManyRequests = 7,
    Unavailable = 8,
    Timeout = 9
}
