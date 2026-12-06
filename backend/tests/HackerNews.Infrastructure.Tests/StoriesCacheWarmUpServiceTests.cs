using HackerNews.Application.Abstractions;
using HackerNews.Domain;
using HackerNews.Infrastructure.HackerNews;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.Tests;

public sealed class StoriesCacheWarmUpServiceTests : IDisposable
{
    private readonly INewestStoriesSource _source = Substitute.For<INewestStoriesSource>();
    private readonly FakeLogger<StoriesCacheWarmUpService> _logger = new();
    private readonly ServiceProvider _provider;

    public StoriesCacheWarmUpServiceTests() =>
        _provider = new ServiceCollection().AddScoped(_ => _source).BuildServiceProvider();

    public void Dispose() => _provider.Dispose();

    private async Task RunAsync(bool enabled)
    {
        using var service = new StoriesCacheWarmUpService(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new HackerNewsOptions { WarmUpOnStartup = enabled }),
            _logger);

        await service.StartAsync(TestContext.Current.CancellationToken);
        await service.ExecuteTask!;
    }

    [Fact]
    public async Task Enabled_LoadsStoriesOnce_AndLogsCompletion()
    {
        _source.GetNewestAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<Story>());

        await RunAsync(enabled: true);

        await _source.Received(1).GetNewestAsync(Arg.Any<CancellationToken>());
        _logger.LatestRecord.Level.Should().Be(LogLevel.Information);
    }

    [Fact]
    public async Task Disabled_DoesNothing()
    {
        await RunAsync(enabled: false);

        await _source.DidNotReceive().GetNewestAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Failure_IsLoggedAndSwallowed_SoTheHostKeepsRunning()
    {
        _source.GetNewestAsync(Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<Story>>(_ => throw new StoriesUnavailableException());

        var act = () => RunAsync(enabled: true);

        await act.Should().NotThrowAsync();
        _logger.LatestRecord.Level.Should().Be(LogLevel.Warning);
    }
}
