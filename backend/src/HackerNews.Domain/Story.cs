namespace HackerNews.Domain;

/// <summary>
/// A Hacker News story that is fit to display. Instances can only be obtained through
/// <see cref="TryCreate"/>, so every <see cref="Story"/> in the system satisfies its invariants:
/// positive id, non-blank title and author, and either a safe absolute http(s) URL or none.
/// </summary>
public sealed record Story
{
    private Story(long id, string title, Uri? url, string author, int score, int commentCount, DateTimeOffset publishedAt)
    {
        Id = id;
        Title = title;
        Url = url;
        Author = author;
        Score = score;
        CommentCount = commentCount;
        PublishedAt = publishedAt;
    }

    public long Id { get; }

    public string Title { get; }

    /// <summary>The external article link, or <c>null</c> for text posts (Ask HN etc.) and unusable URLs.</summary>
    public Uri? Url { get; }

    public string Author { get; }

    public int Score { get; }

    public int CommentCount { get; }

    public DateTimeOffset PublishedAt { get; }

    public bool HasExternalLink => Url is not null;

    /// <summary>The link's host without a leading "www.", e.g. "github.com"; <c>null</c> when there is no link.</summary>
    public string? Domain => Url is null
        ? null
        : Url.Host.StartsWith(DomainConstants.WwwPrefix, StringComparison.OrdinalIgnoreCase)
            ? Url.Host[DomainConstants.WwwPrefix.Length..]
            : Url.Host;

    /// <summary>The story's comments page on Hacker News; always available, used as the fallback link.</summary>
    public Uri DiscussionUrl => new($"{DomainConstants.DiscussionUrlPrefix}{Id}");

    /// <summary>
    /// Creates a story from raw values, or returns <c>null</c> if they can't form a displayable story
    /// (non-positive id, blank title, blank author). An unusable URL does not reject the story; it is
    /// treated as "no link" so the UI falls back to the discussion page.
    /// </summary>
    public static Story? TryCreate(
        long id,
        string? title,
        string? url,
        string? author,
        int score,
        int commentCount,
        DateTimeOffset publishedAt)
    {
        if (id <= 0 || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(author))
        {
            return null;
        }

        return new Story(
            id,
            title.Trim(),
            ParseSafeUrl(url),
            author.Trim(),
            Math.Max(score, 0),
            Math.Max(commentCount, 0),
            publishedAt);
    }

    /// <summary>
    /// Accepts only absolute http/https URLs. The scheme check matters for security
    /// (rejects <c>javascript:</c>/<c>data:</c> links that would be rendered as hrefs) and for
    /// portability: on Linux, <see cref="Uri.TryCreate(string, UriKind, out Uri)"/> parses "/path" as
    /// an absolute <c>file://</c> URI, so "is it absolute?" alone is not enough.
    /// </summary>
    private static Uri? ParseSafeUrl(string? url) =>
        Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri
            : null;
}
