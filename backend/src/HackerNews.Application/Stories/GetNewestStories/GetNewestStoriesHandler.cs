using HackerNews.Application.Abstractions;
using HackerNews.Application.Common;
using HackerNews.Application.Stories.Search;

namespace HackerNews.Application.Stories.GetNewestStories;

/// <summary>
/// Searches the cached snapshot by title and returns the requested page, newest first.
/// In-memory filtering is fine at this size (≤ ~200 stories); a database-backed source would push the
/// predicate into the query instead.
/// </summary>
public sealed class GetNewestStoriesHandler(INewestStoriesSource source)
    : IQueryHandler<GetNewestStoriesQuery, PagedResult<StoryDto>>
{
    public async Task<PagedResult<StoryDto>> HandleAsync(GetNewestStoriesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var stories = await source.GetNewestAsync(cancellationToken);
        var terms = SearchTerms.Parse(query.Search);

        var matches = terms.IsEmpty
            ? stories
            : stories.Where(story => terms.IsMatch(story.Title)).ToList();

        return PagedResult.Create(matches, query.Page, query.PageSize, StoryDto.From);
    }
}
