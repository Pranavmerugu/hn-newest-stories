using HackerNews.Infrastructure.HackerNews;

namespace HackerNews.Infrastructure.Tests;

public class HnItemMapperTests
{
    private static HnItem Item(
        string? type = "story",
        string? title = "Title",
        string? by = "alice",
        string? url = "https://example.com",
        bool deleted = false,
        bool dead = false) =>
        new(Id: 1, type, by, Time: 1_700_000_000, title, url, Score: 5, Descendants: 2, deleted, dead);

    [Fact]
    public void LiveStory_MapsAllFields()
    {
        var story = HnItemMapper.ToStory(Item());

        story.Should().NotBeNull();
        story!.Id.Should().Be(1);
        story.Title.Should().Be("Title");
        story.Author.Should().Be("alice");
        story.Url.Should().Be(new Uri("https://example.com"));
        story.Score.Should().Be(5);
        story.CommentCount.Should().Be(2);
        story.PublishedAt.Should().Be(DateTimeOffset.FromUnixTimeSeconds(1_700_000_000));
    }

    [Fact]
    public void StoryWithoutUrl_IsKept() =>
        HnItemMapper.ToStory(Item(url: null))!.HasExternalLink.Should().BeFalse();

    [Fact]
    public void NullItem_IsSkipped() => HnItemMapper.ToStory(null).Should().BeNull();

    [Fact]
    public void DeletedItem_IsSkipped() => HnItemMapper.ToStory(Item(deleted: true)).Should().BeNull();

    [Fact]
    public void DeadItem_IsSkipped() => HnItemMapper.ToStory(Item(dead: true)).Should().BeNull();

    [Theory]
    [InlineData("job")]
    [InlineData("poll")]
    [InlineData("comment")]
    [InlineData(null)]
    public void NonStoryType_IsSkipped(string? type) => HnItemMapper.ToStory(Item(type: type)).Should().BeNull();

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void MissingTitle_IsSkipped(string? title) => HnItemMapper.ToStory(Item(title: title)).Should().BeNull();
}
