using System.Globalization;
using HackerNews.Api.Constants;
using HackerNews.Application.Abstractions;
using Microsoft.AspNetCore.Diagnostics;

namespace HackerNews.Api.ErrorHandling;

/// <summary>
/// Maps <see cref="StoriesUnavailableException"/> to 503 ProblemDetails with a Retry-After hint.
/// The root cause is logged where it happened (NewestStoriesSource); this logs only the outcome.
/// </summary>
public sealed partial class StoriesUnavailableExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<StoriesUnavailableExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        if (exception is not StoriesUnavailableException)
        {
            return false;
        }

        LogServiceUnavailable(logger, httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        httpContext.Response.Headers.RetryAfter =
            ApiConstants.ServiceUnavailableRetryAfterSeconds.ToString(CultureInfo.InvariantCulture);

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = ErrorMessages.StoriesUnavailableTitle,
                Detail = ErrorMessages.StoriesUnavailableDetail,
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Responding 503 to {Method} {Path}: upstream stories unavailable")]
    private static partial void LogServiceUnavailable(ILogger logger, string method, PathString path);
}
