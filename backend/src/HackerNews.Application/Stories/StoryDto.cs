using HackerNews.Domain;

namespace HackerNews.Application.Stories;

/// <summary>
/// The API's representation of a story. <see cref="Url"/> is null for text posts; <see cref="HnUrl"/>
/// is always set so the client can fall back to the discussion page without extra logic.
/// </summary>
public sealed record StoryDto(
    long Id,
    string Title,
    string? Url,
    string? Domain,
    string HnUrl,
    string Author,
    int Score,
    int CommentCount,
    DateTimeOffset PublishedAt)
{
    public static StoryDto From(Story story)
    {
        ArgumentNullException.ThrowIfNull(story);

        return new StoryDto(
            story.Id,
            story.Title,
            story.Url?.AbsoluteUri,
            story.Domain,
            story.DiscussionUrl.AbsoluteUri,
            story.Author,
            story.Score,
            story.CommentCount,
            story.PublishedAt);
    }
}
