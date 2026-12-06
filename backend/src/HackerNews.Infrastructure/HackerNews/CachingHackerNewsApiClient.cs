using System.Globalization;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>
/// Decorator that adds HybridCache caching to an <see cref="IHackerNewsApiClient"/> (ADR-002, ADR-003).
/// HybridCache runs one factory per key at a time, so concurrent misses share a single upstream call
/// (stampede protection). Exceptions are not cached; null items are.
/// </summary>
public sealed class CachingHackerNewsApiClient : IHackerNewsApiClient
{
    private readonly IHackerNewsApiClient _inner;
    private readonly HybridCache _cache;
    private readonly HybridCacheEntryOptions _idsEntryOptions;
    private readonly HybridCacheEntryOptions _itemEntryOptions;

    public CachingHackerNewsApiClient(IHackerNewsApiClient inner, HybridCache cache, IOptions<HackerNewsOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _inner = inner;
        _cache = cache;
        _idsEntryOptions = CreateEntryOptions(options.Value.IdsCacheDuration);
        _itemEntryOptions = CreateEntryOptions(options.Value.ItemCacheDuration);
    }

    public async Task<IReadOnlyList<long>> GetNewStoryIdsAsync(CancellationToken cancellationToken) =>
        await _cache.GetOrCreateAsync(
            HackerNewsConstants.CacheKeys.NewStoryIds,
            _inner,
            static async (inner, ct) => (await inner.GetNewStoryIdsAsync(ct)).ToArray(),
            _idsEntryOptions,
            cancellationToken: cancellationToken);

    public async Task<HnItem?> GetItemAsync(long id, CancellationToken cancellationToken) =>
        await _cache.GetOrCreateAsync(
            ItemKey(id),
            (Inner: _inner, Id: id),
            static (state, ct) => new ValueTask<HnItem?>(state.Inner.GetItemAsync(state.Id, ct)),
            _itemEntryOptions,
            cancellationToken: cancellationToken);

    internal static string ItemKey(long id) =>
        string.Create(CultureInfo.InvariantCulture, $"{HackerNewsConstants.CacheKeys.ItemPrefix}{id}");

    private static HybridCacheEntryOptions CreateEntryOptions(TimeSpan ttl) =>
        new() { Expiration = ttl, LocalCacheExpiration = ttl };
}
