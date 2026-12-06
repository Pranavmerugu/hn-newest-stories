using System.Diagnostics;
using HackerNews.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>
/// Loads the newest stories once at startup so the cache is warm before users arrive. Runs in the
/// background (startup is not delayed) and never crashes the host: if HN is unreachable it logs and
/// requests fall back to loading on demand. A request arriving mid-warm-up joins the in-flight
/// fetch through HybridCache's stampede protection.
/// </summary>
public sealed partial class StoriesCacheWarmUpService(
    IServiceScopeFactory scopeFactory,
    IOptions<HackerNewsOptions> options,
    ILogger<StoriesCacheWarmUpService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.WarmUpOnStartup)
        {
            return;
        }

        var started = Stopwatch.GetTimestamp();

        try
        {
            // The source is scoped, so a scope is created rather than injecting it into this singleton.
            await using var scope = scopeFactory.CreateAsyncScope();
            var source = scope.ServiceProvider.GetRequiredService<INewestStoriesSource>();

            var stories = await source.GetNewestAsync(stoppingToken);

            LogWarmUpCompleted(logger, stories.Count, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            LogWarmUpFailed(logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Stories cache warmed up with {StoryCount} stories in {ElapsedMs:F0} ms")]
    private static partial void LogWarmUpCompleted(ILogger logger, int storyCount, double elapsedMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stories cache warm-up failed; stories will load on first request")]
    private static partial void LogWarmUpFailed(ILogger logger, Exception exception);
}
