using HackerNews.Application.Abstractions;
using HackerNews.Application.Common;
using HackerNews.Domain;

namespace HackerNews.Application.Stories.GetNewestStories;

/// <summary>
/// Finds (title) and filters (author) the cached snapshot, then returns the requested page.
/// Working on the in-memory snapshot is fine at this size (≤ ~200 stories); a database-backed
/// source would push these predicates down into the query instead.
/// </summary>
public sealed class GetNewestStoriesHandler(INewestStoriesSource source)
    : IQueryHandler<GetNewestStoriesQuery, PagedResult<StoryDto>>
{
    public async Task<PagedResult<StoryDto>> HandleAsync(GetNewestStoriesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var stories = await source.GetNewestAsync(cancellationToken);

        var search = Normalize(query.Search);
        var author = Normalize(query.Author);

        IEnumerable<Story> matches = stories;

        if (search is not null)
        {
            matches = matches.Where(s => s.Title.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (author is not null)
        {
            matches = matches.Where(s => string.Equals(s.Author, author, StringComparison.OrdinalIgnoreCase));
        }

        return PagedResult.Create(matches.ToList(), query.Page, query.PageSize, StoryDto.From);
    }

    /// <summary>Blank or whitespace-only input means "no criterion", not "match nothing".</summary>
    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
