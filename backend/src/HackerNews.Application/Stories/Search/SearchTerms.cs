namespace HackerNews.Application.Stories.Search;

/// <summary>
/// Title search without any query syntax: every word the user typed must appear in the title,
/// in any order, as a whole or partial word, ignoring case. Typing an exact title therefore matches it,
/// and partial words behave like implicit wildcards ("datab" finds "Database").
/// </summary>
public sealed class SearchTerms
{
    public static readonly SearchTerms None = new([]);

    private readonly string[] _words;

    private SearchTerms(string[] words) => _words = words;

    public bool IsEmpty => _words.Length == 0;

    public IReadOnlyList<string> Words => _words;

    /// <summary>Splits on whitespace; blank input means "no search".</summary>
    public static SearchTerms Parse(string? query) =>
        string.IsNullOrWhiteSpace(query)
            ? None
            : new SearchTerms(query
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray());

    public bool IsMatch(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        return _words.All(word => title.Contains(word, StringComparison.OrdinalIgnoreCase));
    }
}
