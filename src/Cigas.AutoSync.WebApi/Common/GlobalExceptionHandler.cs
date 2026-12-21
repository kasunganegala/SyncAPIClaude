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

        if (IsConcurrentChange(exception))
        {
            // A serializable transaction lost to a concurrent change (for example two configuration
            // changes taking the same version). Nothing was saved; the caller can retry.
            LogConcurrentChange(logger, httpContext.Request.Method, httpContext.Request.Path, httpContext.TraceIdentifier);
            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = ProblemTitles.Conflict,
                    Detail = ErrorMessages.General.ConcurrentChange,
                    Extensions = { [ProblemExtensions.Code] = ErrorCodes.General.ConcurrentChange }
                }
            });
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

    private static bool IsConcurrentChange(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is Npgsql.PostgresException
                {
                    SqlState: Npgsql.PostgresErrorCodes.SerializationFailure or Npgsql.PostgresErrorCodes.DeadlockDetected
                })
            {
                return true;
            }
        }

        return false;
    }

    [LoggerMessage(EventId = 5001, Level = LogLevel.Warning, Message = WebApiLogMessages.ConcurrentChange)]
    private static partial void LogConcurrentChange(ILogger logger, string method, string path, string requestId);

    [LoggerMessage(EventId = 5000, Level = LogLevel.Error, Message = WebApiLogMessages.UnhandledException)]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, string path, string requestId);
}
