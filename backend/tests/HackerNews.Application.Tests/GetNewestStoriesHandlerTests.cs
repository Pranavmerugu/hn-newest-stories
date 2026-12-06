using HackerNews.Application.Abstractions;
using HackerNews.Application.Stories.GetNewestStories;
using HackerNews.Domain;

namespace HackerNews.Application.Tests;

public class GetNewestStoriesHandlerTests
{
    private readonly INewestStoriesSource _source = Substitute.For<INewestStoriesSource>();
    private readonly GetNewestStoriesHandler _handler;

    public GetNewestStoriesHandlerTests() => _handler = new GetNewestStoriesHandler(_source);

    private void Given(params Story[] stories) =>
        _source.GetNewestAsync(Arg.Any<CancellationToken>()).Returns(stories);

    private void Given(IReadOnlyList<Story> stories) =>
        _source.GetNewestAsync(Arg.Any<CancellationToken>()).Returns(stories);

    private Task<Common.PagedResult<Stories.StoryDto>> Handle(
        int page = 1, int pageSize = 20, string? search = null) =>
        _handler.HandleAsync(new GetNewestStoriesQuery(page, pageSize, search), TestContext.Current.CancellationToken);

    [Fact]
    public async Task NoCriteria_ReturnsRequestedPageInSourceOrder()
    {
        Given(TestStories.Many(45));

        var result = await Handle(page: 2, pageSize: 20);

        result.Items.Select(s => s.Id).Should().Equal(Enumerable.Range(21, 20).Select(i => (long)i));
        result.TotalCount.Should().Be(45);
    }

    [Fact]
    public async Task Search_MatchesTitleCaseInsensitively()
    {
        Given(
            TestStories.Make(1, "Rust is great"),
            TestStories.Make(2, "Go is fine"),
            TestStories.Make(3, "Trusting RUSTY tools"));

        var result = await Handle(search: "rust");

        result.Items.Select(s => s.Id).Should().Equal(1, 3);
    }

    [Fact]
    public async Task Search_ExactTitle_FindsThatStory()
    {
        Given(
            TestStories.Make(1, "Show HN: A tiny Rust database"),
            TestStories.Make(2, "Show HN: A tiny Go server"));

        var result = await Handle(search: "show hn: a tiny rust database");

        result.Items.Select(s => s.Id).Should().Equal(1);
    }

    [Fact]
    public async Task Search_EveryWordMustAppear_InAnyOrder()
    {
        Given(
            TestStories.Make(1, "Rust embedded database"),
            TestStories.Make(2, "Database tuning in Postgres"),
            TestStories.Make(3, "Rust for beginners"));

        var result = await Handle(search: "database rust");

        result.Items.Select(s => s.Id).Should().Equal(1);
    }

    [Fact]
    public async Task Search_PartialWords_ActLikeWildcards()
    {
        Given(
            TestStories.Make(1, "Kubernetes networking explained"),
            TestStories.Make(2, "Networks of Kubernetes"),
            TestStories.Make(3, "Docker networking"));

        var result = await Handle(search: "kube netw");

        result.Items.Select(s => s.Id).Should().Equal(1, 2);
    }

    [Fact]
    public async Task Search_ExtraWhitespaceBetweenWords_IsIgnored()
    {
        Given(TestStories.Make(1, "Rust embedded database"));

        var result = await Handle(search: "  rust \t  database ");

        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task Search_DoesNotMatchAuthor()
    {
        Given(TestStories.Make(1, "Unrelated title", author: "rustacean"));

        var result = await Handle(search: "rust");

        result.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankSearch_IsIgnored(string? blank)
    {
        Given(TestStories.Many(3));

        var result = await Handle(search: blank);

        result.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Search_IsTrimmed()
    {
        Given(TestStories.Make(1, "Show HN: Thing"));

        var result = await Handle(search: "  show hn  ");

        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task NoMatches_ReturnsEmptyPageWithZeroTotals()
    {
        Given(TestStories.Many(10));

        var result = await Handle(search: "no such title");

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }

    [Fact]
    public async Task PageBeyondFilteredResults_ReturnsEmptyItemsWithTotals()
    {
        Given(TestStories.Many(45));

        var result = await Handle(page: 99, pageSize: 20);

        result.Items.Should().BeEmpty();
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task MapsStoryToDto()
    {
        Given(
            TestStories.Make(7, "With link", "carol", "https://www.example.com/post"),
            TestStories.Make(8, "Ask HN: no link", "dave"));

        var result = await Handle();

        var withLink = result.Items[0];
        withLink.Id.Should().Be(7);
        withLink.Title.Should().Be("With link");
        withLink.Url.Should().Be("https://www.example.com/post");
        withLink.Domain.Should().Be("example.com");
        withLink.HnUrl.Should().Be("https://news.ycombinator.com/item?id=7");
        withLink.Author.Should().Be("carol");
        withLink.Score.Should().Be(7);
        withLink.PublishedAt.Should().Be(TestStories.BaseTime.AddMinutes(-7));

        var noLink = result.Items[1];
        noLink.Url.Should().BeNull();
        noLink.Domain.Should().BeNull();
        noLink.HnUrl.Should().Be("https://news.ycombinator.com/item?id=8");
    }

    [Fact]
    public async Task PassesCancellationTokenToSource()
    {
        Given(TestStories.Many(1));
        using var cts = new CancellationTokenSource();

        await _handler.HandleAsync(new GetNewestStoriesQuery(1, 20), cts.Token);

        await _source.Received(1).GetNewestAsync(cts.Token);
    }
}
