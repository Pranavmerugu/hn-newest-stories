using System.Threading.RateLimiting;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using HackerNews.Api.Constants;
using HackerNews.Api.ErrorHandling;
using HackerNews.Api.Security;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace HackerNews.Api.Configuration;

/// <summary>API-layer (web host) registrations, kept out of Program.cs so the composition root reads as a summary.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Exception handlers run in registration order; the first one returning true wins.</summary>
    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<StoriesUnavailableExceptionHandler>();
        services.AddExceptionHandler<RequestAbortedExceptionHandler>();
        services.AddExceptionHandler<UnhandledExceptionHandler>();
        return services;
    }

    /// <summary>
    /// CORS policy built from validated <see cref="FrontendCorsOptions"/>. Configured lazily via options rather
    /// than read eagerly in Program.cs, so overrides (environment variables, test hosts) are always honoured.
    /// </summary>
    public static IServiceCollection AddFrontendCors(this IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<FrontendCorsOptions>, FrontendCorsOptionsValidator>();
        services.AddOptions<FrontendCorsOptions>()
            .BindConfiguration(FrontendCorsOptions.SectionName)
            .ValidateOnStart();

        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<FrontendCorsOptions>>((cors, frontend) => cors.AddPolicy(
                FrontendCorsOptions.PolicyName,
                policy => policy
                    .WithOrigins([.. frontend.Value.AllowedOrigins])
                    .WithMethods(HttpMethods.Get)
                    .AllowAnyHeader()));

        return services;
    }

    /// <summary>
    /// Fixed-window limit per client IP, applied to the stories endpoints (not health probes). Protects the API and,
    /// through it, Hacker News. Behind Azure App Service the real client IP comes from X-Forwarded-For, which the
    /// platform enables via ASPNETCORE_FORWARDEDHEADERS_ENABLED.
    /// </summary>
    public static IServiceCollection AddClientRateLimiting(this IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<RateLimitingOptions>, RateLimitingOptionsValidator>();
        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.SectionName)
            .ValidateOnStart();

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((limiter, settings) =>
            {
                limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                limiter.OnRejected = RateLimitRejection.WriteProblemAsync;
                limiter.AddPolicy(RateLimitingOptions.PolicyName, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? ApiConstants.RateLimiting.UnknownClientPartition,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = settings.Value.PermitLimit,
                            Window = settings.Value.Window,
                            QueueLimit = 0,
                        }));
            });

        return services;
    }

    /// <summary>HSTS tells browsers to use HTTPS only; sent on HTTPS responses outside Development.</summary>
    public static IServiceCollection AddStrictTransportSecurity(this IServiceCollection services) =>
        services.AddHsts(options =>
        {
            options.MaxAge = TimeSpan.FromDays(ApiConstants.SecurityHeaders.HstsMaxAgeDays);
            options.IncludeSubDomains = true;
        });

    /// <summary>
    /// One structured access-log line per request, plus OpenTelemetry (traces, metrics, logs) exported to
    /// Azure Monitor when an Application Insights connection string is configured.
    /// </summary>
    public static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpLogging(options =>
        {
            options.LoggingFields = HttpLoggingFields.RequestMethod
                | HttpLoggingFields.RequestPath
                | HttpLoggingFields.RequestQuery
                | HttpLoggingFields.ResponseStatusCode
                | HttpLoggingFields.Duration;
            options.CombineLogs = true;
        });

        if (!string.IsNullOrWhiteSpace(configuration[ApiConstants.ConfigurationKeys.ApplicationInsightsConnectionString]))
        {
            services.AddOpenTelemetry().UseAzureMonitor();
        }

        return services;
    }
}
