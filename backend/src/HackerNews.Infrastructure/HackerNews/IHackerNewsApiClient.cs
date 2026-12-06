namespace HackerNews.Infrastructure.HackerNews;

/// <summary>
/// The two HN endpoints we need. Implemented by the raw HTTP client and by the caching decorator,
/// so callers can't tell (and don't care) whether a response came from cache.
/// </summary>
public interface IHackerNewsApiClient
{
    /// <summary>Ids from <c>newstories.json</c>, newest first.</summary>
    Task<IReadOnlyList<long>> GetNewStoryIdsAsync(CancellationToken cancellationToken);

    /// <summary>The item, or <c>null</c> when HN returns JSON <c>null</c> (unknown/removed id).</summary>
    Task<HnItem?> GetItemAsync(long id, CancellationToken cancellationToken);
}
