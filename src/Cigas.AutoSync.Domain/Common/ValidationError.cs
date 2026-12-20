namespace Cigas.AutoSync.Domain.Common;

/// <summary>
/// A validation failure that carries every individual field error.
/// </summary>
public sealed record ValidationError : Error
{
    public ValidationError(IReadOnlyDictionary<string, string[]> errors)
        : base(ErrorCodes.General.Validation, ErrorMessages.General.Validation, ErrorType.Validation)
    {
        Errors = errors;
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
