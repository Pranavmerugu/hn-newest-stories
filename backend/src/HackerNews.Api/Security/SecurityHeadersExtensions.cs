using HackerNews.Api.Constants;

namespace HackerNews.Api.Security;

public static class SecurityHeadersExtensions
{
    /// <summary>
    /// Adds hardening headers to every response. Registered first and applied in <c>OnStarting</c>, so error
    /// responses written by the exception handler (which clears headers) still get them.
    /// The API only returns JSON, so the CSP forbids loading anything and being framed.
    /// </summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = ApiConstants.SecurityHeaders.NoSniff;
                headers.XFrameOptions = ApiConstants.SecurityHeaders.DenyFraming;
                headers.ContentSecurityPolicy = ApiConstants.SecurityHeaders.ContentSecurityPolicy;
                headers[ApiConstants.SecurityHeaders.ReferrerPolicyHeader] = ApiConstants.SecurityHeaders.NoReferrer;
                return Task.CompletedTask;
            });

            return next(context);
        });
}
