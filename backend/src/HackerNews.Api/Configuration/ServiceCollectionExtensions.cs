using Azure.Monitor.OpenTelemetry.AspNetCore;
using HackerNews.Api.Constants;
using HackerNews.Api.ErrorHandling;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpLogging;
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
