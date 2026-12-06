namespace HackerNews.Application.Common;

/// <summary>One page of results plus the totals the client needs to render a paginator.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    /// <summary>0 when there are no results, so "page 1 of 0" never appears.</summary>
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

/// <summary>Factory kept non-generic so callers get type inference: <c>PagedResult.Create(list, ...)</c>.</summary>
public static class PagedResult
{
    /// <summary>
    /// Slices <paramref name="source"/> into the requested page and maps only the items on that page.
    /// A page past the end yields an empty page with correct totals (not an error), so a stale link
    /// still gives the client enough information to recover.
    /// </summary>
    public static PagedResult<TResult> Create<TSource, TResult>(
        IReadOnlyList<TSource> source,
        int page,
        int pageSize,
        Func<TSource, TResult> map)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        // long arithmetic: (page - 1) * pageSize can overflow int for absurd page numbers.
        var skip = (long)(page - 1) * pageSize;

        var items = skip >= source.Count
            ? []
            : source.Skip((int)skip).Take(pageSize).Select(map).ToList();

        return new PagedResult<TResult>(items, page, pageSize, source.Count);
    }
}
