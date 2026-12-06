using HackerNews.Application.Abstractions;
using HackerNews.Infrastructure.HackerNews;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddHackerNewsOptions(configuration);
        services.AddHackerNewsHttpClient();
        services.AddHybridCache();

        // Decorator wiring: callers get the caching client, which wraps the typed HTTP client.
        // Transient, not singleton: a singleton would capture one typed HttpClient forever and
        // defeat IHttpClientFactory's handler rotation (stale DNS).
        services.AddTransient<IHackerNewsApiClient>(sp => ActivatorUtilities.CreateInstance<CachingHackerNewsApiClient>(
            sp, sp.GetRequiredService<HackerNewsApiClient>()));

        services.AddScoped<INewestStoriesSource, NewestStoriesSource>();
        services.AddHostedService<StoriesCacheWarmUpService>();

        return services;
    }

    /// <summary>Binds and validates <see cref="HackerNewsOptions"/>; invalid config fails at startup, not on first request.</summary>
    internal static OptionsBuilder<HackerNewsOptions> AddHackerNewsOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<HackerNewsOptions>, HackerNewsOptionsValidator>();

        return services
            .AddOptions<HackerNewsOptions>()
            .Bind(configuration.GetSection(HackerNewsOptions.SectionName))
            .ValidateOnStart();
    }

    /// <summary>
    /// Registers the typed client with the custom resilience pipeline. Returns the builder so tests can
    /// swap the primary (network) handler while keeping the real pipeline.
    /// </summary>
    internal static IHttpClientBuilder AddHackerNewsHttpClient(this IServiceCollection services)
    {
        var builder = services.AddHttpClient<HackerNewsApiClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<HackerNewsOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);

            // The pipeline's total timeout is the single source of truth for time limits; HttpClient's own
            // 100 s default would otherwise race it and surface as a different exception type.
            client.Timeout = Timeout.InfiniteTimeSpan;
        });

        // The pipeline is built once per name and shared, which is what makes the circuit breaker's
        // state meaningful across requests.
        builder.AddResilienceHandler(HackerNewsConstants.Resilience.PipelineName, (pipeline, context) =>
            HackerNewsResilience.Configure(
                pipeline,
                context.ServiceProvider.GetRequiredService<IOptions<HackerNewsOptions>>().Value.Resilience));

        return builder;
    }
}
