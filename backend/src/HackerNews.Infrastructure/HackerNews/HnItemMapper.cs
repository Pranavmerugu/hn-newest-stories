using HackerNews.Domain;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>Translates raw HN items into domain stories, dropping anything that isn't a live story.</summary>
public static class HnItemMapper
{
    /// <returns>The story, or <c>null</c> for missing, deleted, dead, non-story or invalid items.</returns>
    public static Story? ToStory(HnItem? item)
    {
        if (item is null
            || item.Deleted
            || item.Dead
            || !string.Equals(item.Type, HackerNewsConstants.ItemTypes.Story, StringComparison.Ordinal))
        {
            return null;
        }

        return Story.TryCreate(
            item.Id,
            item.Title,
            item.Url,
            item.By,
            item.Score,
            item.Descendants,
            DateTimeOffset.FromUnixTimeSeconds(item.Time));
    }
}
