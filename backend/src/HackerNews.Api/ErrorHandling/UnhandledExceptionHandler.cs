using HackerNews.Api.Constants;
using Microsoft.AspNetCore.Diagnostics;

namespace HackerNews.Api.ErrorHandling;

/// <summary>
/// Last handler in the chain: logs the full exception server-side and returns a generic 500 ProblemDetails.
/// The response carries the trace id (added by ProblemDetails) for correlation, never exception details.
/// </summary>
public sealed partial class UnhandledExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<UnhandledExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        LogUnhandledException(logger, httpContext.Request.Method, httpContext.Request.Path, exception);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = ErrorMessages.UnexpectedErrorTitle,
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception while processing {Method} {Path}")]
    private static partial void LogUnhandledException(ILogger logger, string method, PathString path, Exception exception);
}
