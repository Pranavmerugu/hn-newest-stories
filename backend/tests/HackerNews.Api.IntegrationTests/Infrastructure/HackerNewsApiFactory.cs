using HackerNews.Infrastructure.HackerNews;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace HackerNews.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API with only the network replaced by <see cref="FakeHackerNewsServer"/>.
/// Runs as "Production" so tests see production behaviour (e.g. no exception details).
/// </summary>
public sealed class HackerNewsApiFactory : WebApplicationFactory<Program>
{
    public const string AllowedOrigin = "https://frontend.test";

    public FakeHackerNewsServer HackerNews { get; } = new();

    /// <summary>Extra service overrides for a specific test.</summary>
    public Action<IServiceCollection>? ConfigureServices { get; init; }

    public TimeSpan IdsCacheDuration { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>Off by default so tests control exactly when HN is called.</summary>
    public bool WarmUpOnStartup { get; init; }

    /// <summary>High by default so only the rate-limit tests ever hit the limit (all test requests share one partition).</summary>
    public int RateLimitPermitLimit { get; init; } = 10_000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");

        builder.UseSetting("Cors:AllowedOrigins:0", AllowedOrigin);
        builder.UseSetting("HackerNews:WarmUpOnStartup", WarmUpOnStartup.ToString());
        builder.UseSetting("HackerNews:IdsCacheDuration", IdsCacheDuration.ToString("c", System.Globalization.CultureInfo.InvariantCulture));
        builder.UseSetting("HackerNews:Resilience:RetryBaseDelay", "00:00:00");
        builder.UseSetting("HackerNews:Resilience:MaxRetryAttempts", "1");
        builder.UseSetting("RateLimiting:PermitLimit", RateLimitPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));

        builder.ConfigureTestServices(services =>
        {
            // Same named client as production: the real resilience pipeline stays in place above the fake.
            services.AddHttpClient<HackerNewsApiClient>().ConfigurePrimaryHttpMessageHandler(() => HackerNews);
            ConfigureServices?.Invoke(services);
        });
    }
}
