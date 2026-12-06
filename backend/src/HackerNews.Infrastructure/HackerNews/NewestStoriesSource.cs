using HackerNews.Application.Abstractions;
using HackerNews.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>
/// Adapts the HN API to the application's <see cref="INewestStoriesSource"/> port (ADR-004):
/// loads the newest ids, fetches items with bounded parallelism, and returns whatever succeeded.
/// </summary>
public sealed partial class NewestStoriesSource(
    IHackerNewsApiClient client,
    IOptions<HackerNewsOptions> options,
    ILogger<NewestStoriesSource> logger) : INewestStoriesSource
{
    private readonly HackerNewsOptions _options = options.Value;

    public async Task<IReadOnlyList<Story>> GetNewestAsync(CancellationToken cancellationToken)
    {
        var ids = (await GetIdsAsync(cancellationToken)).Take(_options.MaxStories).ToArray();

        // Each task writes only to its own slot, so no locking is needed and newest-first order
        // is preserved even though items complete in any order.
        var results = new ItemResult[ids.Length];

        await Parallel.ForEachAsync(
            Enumerable.Range(0, ids.Length),
            new ParallelOptions { MaxDegreeOfParallelism = _options.MaxDegreeOfParallelism, CancellationToken = cancellationToken },
            async (index, ct) => results[index] = await LoadAsync(ids[index], ct));

        if (ids.Length > 0 && results.All(r => r.Failed))
        {
            // Every item failed: returning an empty list would look like "no stories" rather than an outage.
            throw new StoriesUnavailableException("All Hacker News item requests failed.");
        }

        return results.Where(r => r.Story is not null).Select(r => r.Story!).ToList();
    }

    private async Task<IReadOnlyList<long>> GetIdsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await client.GetNewStoryIdsAsync(cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            LogIdsFailed(logger, ex);
            throw new StoriesUnavailableException("Could not load the newest story ids from Hacker News.", ex);
        }
    }

    private async Task<ItemResult> LoadAsync(long id, CancellationToken cancellationToken)
    {
        try
        {
            return new ItemResult(HnItemMapper.ToStory(await client.GetItemAsync(id, cancellationToken)), Failed: false);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Partial failure: skip this item, keep the rest. Caller cancellation is not swallowed.
            LogItemFailed(logger, id, ex);
            return new ItemResult(null, Failed: true);
        }
    }

    private readonly record struct ItemResult(Story? Story, bool Failed);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to load the newest story ids from Hacker News")]
    private static partial void LogIdsFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipping Hacker News item {ItemId}: request failed")]
    private static partial void LogItemFailed(ILogger logger, long itemId, Exception exception);
}
