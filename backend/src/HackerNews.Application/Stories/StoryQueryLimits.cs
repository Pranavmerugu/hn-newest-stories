namespace HackerNews.Application.Stories;

/// <summary>Paging and search bounds for story queries; shared by API validation and the frontend contract.</summary>
public static class StoryQueryLimits
{
    public const int DefaultPage = 1;
    public const int MinPage = 1;
    public const int MaxPage = 10_000;

    public const int DefaultPageSize = 20;
    public const int MinPageSize = 1;
    public const int MaxPageSize = 50;

    public const int MaxSearchLength = 100;

    /// <summary>HN usernames are at most 15 characters.</summary>
    public const int MaxAuthorLength = 15;
}
