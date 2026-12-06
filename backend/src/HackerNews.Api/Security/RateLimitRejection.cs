using System.Globalization;
using System.Threading.RateLimiting;
using HackerNews.Api.Constants;
using Microsoft.AspNetCore.RateLimiting;

namespace HackerNews.Api.Security;

/// <summary>Turns a rate-limit rejection into a 429 ProblemDetails with a Retry-After hint.</summary>
internal static partial class RateLimitRejection
{
    public static async ValueTask WriteProblemAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        // The client IP is deliberately not logged: it is personal data, and the path is enough to spot abuse.
        var logger = httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RateLimitRejection));
        LogRejected(logger, httpContext.Request.Method, httpContext.Request.Path);

        var problemDetails = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = ErrorMessages.TooManyRequestsTitle,
                Detail = ErrorMessages.TooManyRequestsDetail,
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rate limit exceeded for {Method} {Path}; responding 429")]
    private static partial void LogRejected(ILogger logger, string method, PathString path);
}
