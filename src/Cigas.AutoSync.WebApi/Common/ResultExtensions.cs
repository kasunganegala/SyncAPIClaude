namespace Cigas.AutoSync.WebApi.Common;

/// <summary>Maps failed <see cref="Result"/>s to RFC 9457 problem details (written through IProblemDetailsService).</summary>
public static class ResultExtensions
{
    public static ProblemHttpResult ToProblem(this Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException(ErrorMessages.General.SuccessWithError);
        }

        return ToProblem(result.Error);
    }

    public static ProblemHttpResult ToProblem(this Error error)
    {
        (int status, string title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, ProblemTitles.Validation),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, ProblemTitles.NotFound),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, ProblemTitles.Conflict),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, ProblemTitles.Unauthorized),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, ProblemTitles.Forbidden),
            ErrorType.PayloadTooLarge => (StatusCodes.Status413PayloadTooLarge, ProblemTitles.PayloadTooLarge),
            ErrorType.TooManyRequests => (StatusCodes.Status429TooManyRequests, ProblemTitles.TooManyRequests),
            ErrorType.Unavailable => (StatusCodes.Status503ServiceUnavailable, ProblemTitles.Unavailable),
            ErrorType.Timeout => (StatusCodes.Status504GatewayTimeout, ProblemTitles.Timeout),
            _ => (StatusCodes.Status500InternalServerError, ProblemTitles.Failure)
        };

        var extensions = new Dictionary<string, object?> { [ProblemExtensions.Code] = error.Code };
        if (error is ValidationError validation)
        {
            extensions[ProblemExtensions.Errors] = validation.Errors;
        }

        return TypedResults.Problem(
            detail: error.Description,
            statusCode: status,
            title: title,
            type: $"https://httpstatuses.io/{status}",
            extensions: extensions);
    }
}
