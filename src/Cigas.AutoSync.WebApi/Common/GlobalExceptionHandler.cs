using Microsoft.AspNetCore.Diagnostics;

namespace Cigas.AutoSync.WebApi.Common;

/// <summary>
/// Last-resort handler for unexpected exceptions. Expected failures use the Result pattern; anything
/// thrown is logged with the request ID and returned as a 500 problem without internal details.
/// Database outages become 503 so that agents retry (SAD 6.6.2 step 5).
/// </summary>
internal sealed partial class GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            return true;
        }

        LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path, httpContext.TraceIdentifier);

        bool unavailable = exception is Npgsql.NpgsqlException or TimeoutException
                           || exception.InnerException is Npgsql.NpgsqlException or TimeoutException;
        if (exception is BadHttpRequestException badRequest)
        {
            httpContext.Response.StatusCode = badRequest.StatusCode;
        }
        else
        {
            httpContext.Response.StatusCode = unavailable ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status500InternalServerError;
        }

        if (unavailable)
        {
            httpContext.Response.Headers[HeaderNames.RetryAfter] = "30";
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = httpContext.Response.StatusCode,
                Title = exception is BadHttpRequestException ? ErrorMessages.General.BadRequest
                    : unavailable ? ProblemTitles.Unavailable : ErrorMessages.General.UnexpectedTitle,
                Detail = exception is BadHttpRequestException ? exception.Message
                    : unavailable ? ErrorMessages.General.Unavailable : ErrorMessages.General.Unexpected,
                Extensions =
                {
                    [ProblemExtensions.Code] = exception is BadHttpRequestException ? ErrorCodes.General.BadRequest
                        : unavailable ? ErrorCodes.General.Unavailable : ErrorCodes.General.Unexpected
                }
            }
        });
    }

    [LoggerMessage(EventId = 5000, Level = LogLevel.Error, Message = WebApiLogMessages.UnhandledException)]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, string path, string requestId);
}
