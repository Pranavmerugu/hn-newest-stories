namespace HackerNews.Domain;

public static class DomainConstants
{
    /// <summary>Append the item id to get a story's comments page.</summary>
    public const string DiscussionUrlPrefix = "https://news.ycombinator.com/item?id=";

    /// <summary>Stripped from hosts when displaying a story's domain.</summary>
    public const string WwwPrefix = "www.";
}
