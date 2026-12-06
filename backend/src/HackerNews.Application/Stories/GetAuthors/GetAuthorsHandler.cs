using HackerNews.Application.Abstractions;

namespace HackerNews.Application.Stories.GetAuthors;

public sealed class GetAuthorsHandler(INewestStoriesSource source)
    : IQueryHandler<GetAuthorsQuery, IReadOnlyList<string>>
{
    public async Task<IReadOnlyList<string>> HandleAsync(GetAuthorsQuery query, CancellationToken cancellationToken)
    {
        var stories = await source.GetNewestAsync(cancellationToken);

        // Same comparer for Distinct and OrderBy: the author filter matches case-insensitively,
        // so suggesting both "PG" and "pg" would offer two options that behave identically.
        return stories
            .Select(s => s.Author)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
