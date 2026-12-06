namespace HackerNews.Application.Stories.GetNewestStories;

/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Stories per page.</param>
/// <param name="Search">"Find": case-insensitive substring match on the title (ADR-014).</param>
/// <param name="Author">"Filter": case-insensitive exact match on the author (ADR-014).</param>
public sealed record GetNewestStoriesQuery(int Page, int PageSize, string? Search = null, string? Author = null);
