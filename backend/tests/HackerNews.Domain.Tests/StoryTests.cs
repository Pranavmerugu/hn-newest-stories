namespace HackerNews.Domain.Tests;

public class StoryTests
{
    private static readonly DateTimeOffset PublishedAt = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private static Story? Create(
        long id = 42,
        string? title = "A title",
        string? url = "https://example.com/article",
        string? author = "pg",
        int score = 10,
        int commentCount = 3) =>
        Story.TryCreate(id, title, url, author, score, commentCount, PublishedAt);

    [Fact]
    public void TryCreate_WithValidData_MapsEveryField()
    {
        var story = Create();

        story.Should().NotBeNull();
        story!.Id.Should().Be(42);
        story.Title.Should().Be("A title");
        story.Url.Should().Be(new Uri("https://example.com/article"));
        story.Author.Should().Be("pg");
        story.Score.Should().Be(10);
        story.CommentCount.Should().Be(3);
        story.PublishedAt.Should().Be(PublishedAt);
        story.HasExternalLink.Should().BeTrue();
    }

    [Fact]
    public void TryCreate_TrimsTitleAndAuthor()
    {
        var story = Create(title: "  Spaced out  ", author: " dang ");

        story!.Title.Should().Be("Spaced out");
        story.Author.Should().Be("dang");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryCreate_WithMissingTitle_ReturnsNull(string? title) =>
        Create(title: title).Should().BeNull();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void TryCreate_WithMissingAuthor_ReturnsNull(string? author) =>
        Create(author: author).Should().BeNull();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TryCreate_WithNonPositiveId_ReturnsNull(long id) =>
        Create(id: id).Should().BeNull();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryCreate_WithoutUrl_KeepsStoryWithoutExternalLink(string? url)
    {
        var story = Create(url: url);

        story.Should().NotBeNull("text posts such as Ask HN are valid stories without a link");
        story!.Url.Should().BeNull();
        story.HasExternalLink.Should().BeFalse();
        story.Domain.Should().BeNull();
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("/relative/path")]
    [InlineData("not a url")]
    [InlineData("ftp://example.com/file.txt")]
    [InlineData("mailto:someone@example.com")]
    public void TryCreate_WithUnsafeOrNonHttpUrl_TreatsStoryAsHavingNoLink(string url)
    {
        var story = Create(url: url);

        story.Should().NotBeNull();
        story!.Url.Should().BeNull();
        story.HasExternalLink.Should().BeFalse();
    }

    [Theory]
    [InlineData("http://example.com/a")]
    [InlineData("https://example.com/a?b=c#d")]
    public void TryCreate_WithHttpOrHttpsUrl_KeepsIt(string url) =>
        Create(url: url)!.Url.Should().Be(new Uri(url));

    [Theory]
    [InlineData("https://www.example.com/a", "example.com")]
    [InlineData("https://blog.example.dev/post", "blog.example.dev")]
    [InlineData("https://WWW.Example.org", "example.org")]
    public void Domain_IsHostWithoutWww(string url, string expected) =>
        Create(url: url)!.Domain.Should().Be(expected);

    [Fact]
    public void DiscussionUrl_PointsToHackerNewsItemPage() =>
        Create(id: 8863)!.DiscussionUrl.Should().Be(new Uri("https://news.ycombinator.com/item?id=8863"));

    [Fact]
    public void TryCreate_ClampsNegativeCountsToZero()
    {
        var story = Create(score: -5, commentCount: -1);

        story!.Score.Should().Be(0);
        story.CommentCount.Should().Be(0);
    }
}
