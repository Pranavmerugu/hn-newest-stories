using HackerNews.Domain;

namespace HackerNews.Application.Tests;

/// <summary>Builders for valid <see cref="Story"/> instances (the domain only exposes TryCreate).</summary>
internal static class TestStories
{
    public static readonly DateTimeOffset BaseTime = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    public static Story Make(long id, string title = "Story", string author = "alice", string? url = null) =>
        Story.TryCreate(id, title, url, author, score: (int)id, commentCount: 0, BaseTime.AddMinutes(-id))
        ?? throw new InvalidOperationException("Test data must describe a valid story.");

    /// <summary>Stories with ids 1..count, titled "Story {id}", newest (id 1) first.</summary>
    public static IReadOnlyList<Story> Many(int count) =>
        Enumerable.Range(1, count).Select(i => Make(i, $"Story {i}")).ToList();
}
