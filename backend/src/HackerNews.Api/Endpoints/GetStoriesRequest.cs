using System.ComponentModel.DataAnnotations;
using HackerNews.Application.Stories;
using HackerNews.Application.Stories.GetNewestStories;

namespace HackerNews.Api.Endpoints;

/// <summary>Query string of <c>GET /api/stories</c>; validated by .NET 10 minimal-API validation before the handler runs.</summary>
public sealed record GetStoriesRequest(
    [property: Range(StoryQueryLimits.MinPage, StoryQueryLimits.MaxPage)]
    int Page = StoryQueryLimits.DefaultPage,
    [property: Range(StoryQueryLimits.MinPageSize, StoryQueryLimits.MaxPageSize)]
    int PageSize = StoryQueryLimits.DefaultPageSize,
    [property: StringLength(StoryQueryLimits.MaxSearchLength)]
    string? Search = null,
    [property: StringLength(StoryQueryLimits.MaxAuthorLength)]
    string? Author = null)
{
    public GetNewestStoriesQuery ToQuery() => new(Page, PageSize, Search, Author);
}
