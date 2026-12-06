using HackerNews.Application.Abstractions;
using HackerNews.Infrastructure.HackerNews;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.Tests;

public class NewestStoriesSourceTests
{
    private readonly IHackerNewsApiClient _client = Substitute.For<IHackerNewsApiClient>();
    private readonly FakeLogger<NewestStoriesSource> _logger = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static HnItem Story(long id, string? title = null) =>
        new(id, "story", "alice", 1_700_000_000, title ?? $"Story {id}", null, 1, 0, false, false);

    private NewestStoriesSource CreateSut(int maxStories = 200, int parallelism = 10) =>
        new(_client, Options.Create(new HackerNewsOptions { MaxStories = maxStories, MaxDegreeOfParallelism = parallelism }), _logger);

    private void GivenIds(params long[] ids) =>
        _client.GetNewStoryIdsAsync(Arg.Any<CancellationToken>()).Returns(ids);

    private void GivenItemsAreStories() =>
        _client.GetItemAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(ci => Story(ci.Arg<long>()));

    [Fact]
    public async Task PreservesNewestFirstOrder_EvenWhenItemsCompleteOutOfOrder()
    {
        GivenIds(1, 2, 3, 4, 5);
        _client.GetItemAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns<Task<HnItem?>>(async ci =>
        {
            var id = ci.Arg<long>();
            await Task.Delay(TimeSpan.FromMilliseconds(10 * (6 - id)), ci.Arg<CancellationToken>()); // id 1 finishes last
            return Story(id);
        });

        var stories = await CreateSut().GetNewestAsync(Ct);

        stories.Select(s => s.Id).Should().Equal(1, 2, 3, 4, 5);
    }

    [Fact]
    public async Task LoadsAtMostMaxStories()
    {
        GivenIds(Enumerable.Range(1, 10).Select(i => (long)i).ToArray());
        GivenItemsAreStories();

        var stories = await CreateSut(maxStories: 3).GetNewestAsync(Ct);

        stories.Select(s => s.Id).Should().Equal(1, 2, 3);
        await _client.DidNotReceive().GetItemAsync(4, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SkipsItemsThatAreNotDisplayableStories()
    {
        GivenIds(1, 2, 3, 4, 5, 6);
        _client.GetItemAsync(1, Arg.Any<CancellationToken>()).Returns(Story(1));
        _client.GetItemAsync(2, Arg.Any<CancellationToken>()).Returns((HnItem?)null);
        _client.GetItemAsync(3, Arg.Any<CancellationToken>()).Returns(Story(3) with { Deleted = true });
        _client.GetItemAsync(4, Arg.Any<CancellationToken>()).Returns(Story(4) with { Dead = true });
        _client.GetItemAsync(5, Arg.Any<CancellationToken>()).Returns(Story(5) with { Type = "job" });
        _client.GetItemAsync(6, Arg.Any<CancellationToken>()).Returns(Story(6) with { Title = null });

        var stories = await CreateSut().GetNewestAsync(Ct);

        stories.Select(s => s.Id).Should().Equal(1);
    }

    [Fact]
    public async Task PartialFailure_ReturnsTheRest_AndLogsAWarning()
    {
        GivenIds(1, 2, 3);
        GivenItemsAreStories();
        _client.GetItemAsync(2, Arg.Any<CancellationToken>()).Returns<HnItem?>(_ => throw new HttpRequestException("boom"));

        var stories = await CreateSut().GetNewestAsync(Ct);

        stories.Select(s => s.Id).Should().Equal(1, 3);
        _logger.Collector.GetSnapshot().Should().ContainSingle(r => r.Level == LogLevel.Warning)
            .Which.Message.Should().Contain("2");
    }

    [Fact]
    public async Task AllItemsFail_ThrowsStoriesUnavailable()
    {
        GivenIds(1, 2);
        _client.GetItemAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns<HnItem?>(_ => throw new HttpRequestException("down"));

        var act = () => CreateSut().GetNewestAsync(Ct);

        await act.Should().ThrowAsync<StoriesUnavailableException>();
    }

    [Fact]
    public async Task AllItemsMissing_ReturnsEmpty_BecauseThatIsNotAnOutage()
    {
        GivenIds(1, 2);
        _client.GetItemAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns((HnItem?)null);

        var stories = await CreateSut().GetNewestAsync(Ct);

        stories.Should().BeEmpty();
    }

    [Fact]
    public async Task IdsFailure_ThrowsStoriesUnavailable_WithCause()
    {
        var cause = new HttpRequestException("down");
        _client.GetNewStoryIdsAsync(Arg.Any<CancellationToken>()).Returns<IReadOnlyList<long>>(_ => throw cause);

        var act = () => CreateSut().GetNewestAsync(Ct);

        (await act.Should().ThrowAsync<StoriesUnavailableException>()).Which.InnerException.Should().BeSameAs(cause);
        _logger.Collector.GetSnapshot().Should().ContainSingle(r => r.Level == LogLevel.Error);
    }

    [Fact]
    public async Task EmptyFeed_ReturnsEmpty()
    {
        GivenIds();

        var stories = await CreateSut().GetNewestAsync(Ct);

        stories.Should().BeEmpty();
    }

    [Fact]
    public async Task NeverExceedsMaxDegreeOfParallelism()
    {
        GivenIds(Enumerable.Range(1, 30).Select(i => (long)i).ToArray());
        int current = 0, peak = 0;
        _client.GetItemAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns<Task<HnItem?>>(async ci =>
        {
            var now = Interlocked.Increment(ref current);
            InterlockedMax(ref peak, now);
            await Task.Delay(5, ci.Arg<CancellationToken>());
            Interlocked.Decrement(ref current);
            return Story(ci.Arg<long>());
        });

        await CreateSut(parallelism: 4).GetNewestAsync(Ct);

        peak.Should().BeInRange(1, 4);
    }

    [Fact]
    public async Task CallerCancellation_PropagatesAndIsNotLoggedAsItemFailure()
    {
        GivenIds(1, 2, 3);
        using var cts = new CancellationTokenSource();
        _client.GetItemAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns<Task<HnItem?>>(async ci =>
        {
            await cts.CancelAsync();
            ci.Arg<CancellationToken>().ThrowIfCancellationRequested();
            return Story(ci.Arg<long>());
        });

        var act = () => CreateSut().GetNewestAsync(cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _logger.Collector.GetSnapshot().Should().BeEmpty();
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int snapshot;
        while ((snapshot = Volatile.Read(ref target)) < value
               && Interlocked.CompareExchange(ref target, value, snapshot) != snapshot)
        {
        }
    }
}
