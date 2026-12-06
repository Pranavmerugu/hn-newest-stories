namespace HackerNews.Application.Stories.GetNewestStories;

/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Stories per page.</param>
/// <param name="Search">Words to find in titles; see <see cref="Search.SearchTerms"/>.</param>
public sealed record GetNewestStoriesQuery(int Page, int PageSize, string? Search = null);
