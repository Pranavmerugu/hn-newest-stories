using HackerNews.Infrastructure.HackerNews;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.Tests;

public sealed class CachingHackerNewsApiClientTests : IDisposable
{
    private static readonly HnItem SampleItem = new(1, "story", "alice", 1, "Title", null, 1, 0, false, false);

    private readonly IHackerNewsApiClient _inner = Substitute.For<IHackerNewsApiClient>();
    private readonly ServiceProvider _provider = new ServiceCollection().AddHybridCache().Services.BuildServiceProvider();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private CachingHackerNewsApiClient CreateSut(TimeSpan? idsTtl = null, TimeSpan? itemTtl = null) =>
        new(
            _inner,
            _provider.GetRequiredService<HybridCache>(),
            Options.Create(new HackerNewsOptions
            {
                IdsCacheDuration = idsTtl ?? TimeSpan.FromMinutes(1),
                ItemCacheDuration = itemTtl ?? TimeSpan.FromMinutes(10),
            }));

    public void Dispose() => _provider.Dispose();

    [Fact]
    public async Task Ids_SecondCallWithinTtl_IsServedFromCache()
    {
        _inner.GetNewStoryIdsAsync(Arg.Any<CancellationToken>()).Returns([3L, 2L, 1L]);
        var sut = CreateSut();

        await sut.GetNewStoryIdsAsync(Ct);
        var second = await sut.GetNewStoryIdsAsync(Ct);

        second.Should().Equal(3L, 2L, 1L);
        await _inner.Received(1).GetNewStoryIdsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Item_IsCachedPerId()
    {
        _inner.GetItemAsync(Arg.Any<long>(), Arg.Any<CancellationToken>())
            .Returns(ci => SampleItem with { Id = ci.Arg<long>() });
        var sut = CreateSut();

        (await sut.GetItemAsync(1, Ct))!.Id.Should().Be(1);
        (await sut.GetItemAsync(2, Ct))!.Id.Should().Be(2);
        (await sut.GetItemAsync(1, Ct))!.Id.Should().Be(1);

        await _inner.Received(1).GetItemAsync(1, Arg.Any<CancellationToken>());
        await _inner.Received(1).GetItemAsync(2, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NullItem_IsCached_SoRemovedIdsAreNotRefetched()
    {
        _inner.GetItemAsync(7, Arg.Any<CancellationToken>()).Returns((HnItem?)null);
        var sut = CreateSut();

        (await sut.GetItemAsync(7, Ct)).Should().BeNull();
        (await sut.GetItemAsync(7, Ct)).Should().BeNull();

        await _inner.Received(1).GetItemAsync(7, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Failure_IsNotCached_SoTheNextCallRetries()
    {
        _inner.GetItemAsync(1, Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<HnItem?>(new HttpRequestException("boom")),
                _ => Task.FromResult<HnItem?>(SampleItem));
        var sut = CreateSut();

        await FluentActions.Awaiting(() => sut.GetItemAsync(1, Ct)).Should().ThrowAsync<HttpRequestException>();
        var item = await sut.GetItemAsync(1, Ct);

        item.Should().Be(SampleItem);
        await _inner.Received(2).GetItemAsync(1, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ConcurrentMisses_ShareOneUpstreamCall()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<long>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _inner.GetNewStoryIdsAsync(Arg.Any<CancellationToken>()).Returns(gate.Task);
        var sut = CreateSut();

        var callers = Enumerable.Range(0, 20).Select(_ => sut.GetNewStoryIdsAsync(Ct)).ToArray();
        gate.SetResult([1L]);
        var results = await Task.WhenAll(callers);

        results.Should().AllSatisfy(r => r.Should().Equal(1L));
        await _inner.Received(1).GetNewStoryIdsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AfterIdsTtl_IdsAreRefetched_WhileItemsStayCached()
    {
        _inner.GetNewStoryIdsAsync(Arg.Any<CancellationToken>()).Returns([1L]);
        _inner.GetItemAsync(1, Arg.Any<CancellationToken>()).Returns(SampleItem);
        var sut = CreateSut(idsTtl: TimeSpan.FromMilliseconds(200), itemTtl: TimeSpan.FromMinutes(10));

        await sut.GetNewStoryIdsAsync(Ct);
        await sut.GetItemAsync(1, Ct);
        await Task.Delay(TimeSpan.FromMilliseconds(500), Ct);
        await sut.GetNewStoryIdsAsync(Ct);
        await sut.GetItemAsync(1, Ct);

        await _inner.Received(2).GetNewStoryIdsAsync(Arg.Any<CancellationToken>());
        await _inner.Received(1).GetItemAsync(1, Arg.Any<CancellationToken>());
    }
}
