using HackerNews.Api.Constants;
using Microsoft.AspNetCore.Diagnostics;

namespace HackerNews.Api.ErrorHandling;

/// <summary>
/// A client disconnecting mid-request (e.g. the SPA cancelling a stale search) is not a server error:
/// log at Information and answer 499 instead of logging an Error and returning 500.
/// </summary>
public sealed partial class RequestAbortedExceptionHandler(ILogger<RequestAbortedExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        if (exception is not OperationCanceledException || !httpContext.RequestAborted.IsCancellationRequested)
        {
            return ValueTask.FromResult(false);
        }

        LogRequestAborted(logger, httpContext.Request.Method, httpContext.Request.Path);
        httpContext.Response.StatusCode = ApiConstants.StatusCodes.ClientClosedRequest;
        return ValueTask.FromResult(true);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Client aborted {Method} {Path}")]
    private static partial void LogRequestAborted(ILogger logger, string method, PathString path);
}
