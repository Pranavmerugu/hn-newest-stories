using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HackerNews.Api.IntegrationTests.Infrastructure;
using HackerNews.Application.Common;
using HackerNews.Application.Stories;

namespace HackerNews.Api.IntegrationTests;

public sealed class StoriesEndpointTests : IAsyncDisposable
{
    private readonly HackerNewsApiFactory _factory = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private Task<PagedResult<StoryDto>?> GetPage(string query = "") =>
        _factory.CreateClient().GetFromJsonAsync<PagedResult<StoryDto>>($"/api/stories{query}", Ct);

    private void GivenStories(int count)
    {
        for (var id = 1; id <= count; id++)
        {
            _factory.HackerNews.WithStory(id, $"Story {id}");
        }

        _factory.HackerNews.Publish();
    }

    [Fact]
    public async Task GetStories_ReturnsTheDocumentedJsonContract()
    {
        _factory.HackerNews.WithStory(1, "Show HN: Thing", by: "pg", url: "https://www.example.com/x", score: 42, comments: 7).Publish();

        var response = await _factory.CreateClient().GetAsync("/api/stories", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var root = json.RootElement;
        root.GetProperty("page").GetInt32().Should().Be(1);
        root.GetProperty("pageSize").GetInt32().Should().Be(20);
        root.GetProperty("totalCount").GetInt32().Should().Be(1);
        root.GetProperty("totalPages").GetInt32().Should().Be(1);

        var story = root.GetProperty("items")[0];
        story.GetProperty("id").GetInt64().Should().Be(1);
        story.GetProperty("title").GetString().Should().Be("Show HN: Thing");
        story.GetProperty("url").GetString().Should().Be("https://www.example.com/x");
        story.GetProperty("domain").GetString().Should().Be("example.com");
        story.GetProperty("hnUrl").GetString().Should().Be("https://news.ycombinator.com/item?id=1");
        story.GetProperty("author").GetString().Should().Be("pg");
        story.GetProperty("score").GetInt32().Should().Be(42);
        story.GetProperty("commentCount").GetInt32().Should().Be(7);
        story.GetProperty("publishedAt").GetDateTimeOffset().Should().Be(DateTimeOffset.FromUnixTimeSeconds(1_700_000_001));
    }

    [Fact]
    public async Task GetStories_ReturnsNewestFirst()
    {
        GivenStories(3);

        var page = await GetPage();

        page!.Items.Select(s => s.Id).Should().Equal(3, 2, 1);
    }

    [Fact]
    public async Task StoryWithoutUrl_HasNullUrlAndDiscussionLink()
    {
        _factory.HackerNews.WithStory(5, "Ask HN: Anything?").Publish();

        var story = (await GetPage())!.Items.Single();

        story.Url.Should().BeNull();
        story.Domain.Should().BeNull();
        story.HnUrl.Should().Be("https://news.ycombinator.com/item?id=5");
    }

    [Fact]
    public async Task NonDisplayableItems_AreExcluded()
    {
        _factory.HackerNews
            .WithStory(1, "Visible")
            .WithItem(2, new { id = 2, type = "story", deleted = true, time = 1 })
            .WithItem(3, new { id = 3, type = "story", dead = true, by = "x", title = "Dead", time = 1 })
            .WithItem(4, new { id = 4, type = "job", by = "x", title = "Hiring", time = 1 })
            .WithItem(5, new { id = 5, type = "story", by = "x", time = 1 })
            .WithItem(6, null)
            .Publish();

        var page = await GetPage();

        page!.Items.Select(s => s.Title).Should().Equal("Visible");
    }

    [Fact]
    public async Task LastPartialPage_AndPageBeyondTheEnd()
    {
        GivenStories(45);

        var last = await GetPage("?page=3&pageSize=20");
        var beyond = await GetPage("?page=9&pageSize=20");

        last!.Items.Should().HaveCount(5);
        last.TotalPages.Should().Be(3);
        beyond!.Items.Should().BeEmpty();
        beyond.TotalCount.Should().Be(45);
        beyond.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task Search_FindsByTitle_AndAuthor_FiltersExactly()
    {
        _factory.HackerNews
            .WithStory(1, "Rust in production", by: "alice")
            .WithStory(2, "Rust for beginners", by: "bob")
            .WithStory(3, "Go tips", by: "alice")
            .Publish();

        var byTitle = await GetPage("?search=RUST");
        var byAuthor = await GetPage("?author=Alice");
        var both = await GetPage("?search=rust&author=alice");
        var none = await GetPage("?search=python");

        byTitle!.Items.Select(s => s.Id).Should().Equal(2, 1);
        byAuthor!.Items.Select(s => s.Id).Should().Equal(3, 1);
        both!.Items.Select(s => s.Id).Should().Equal(1);
        none!.TotalCount.Should().Be(0);
        none.TotalPages.Should().Be(0);
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?page=10001")]
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=51")]
    [InlineData("?author=abcdefghijklmnop")] // 16 chars
    public async Task InvalidQuery_Returns400ValidationProblem(string query)
    {
        GivenStories(1);

        var response = await _factory.CreateClient().GetAsync($"/api/stories{query}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        json.RootElement.TryGetProperty("errors", out _).Should().BeTrue();
    }

    [Fact]
    public async Task SearchLongerThanLimit_Returns400()
    {
        var response = await _factory.CreateClient().GetAsync($"/api/stories?search={new string('a', 101)}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task NonNumericPage_Returns400()
    {
        var response = await _factory.CreateClient().GetAsync("/api/stories?page=abc", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task HackerNewsDown_Returns503ProblemWithRetryAfter()
    {
        _factory.HackerNews.FailWith = HttpStatusCode.InternalServerError;

        var response = await _factory.CreateClient().GetAsync("/api/stories", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        response.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromSeconds(30));
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        json.RootElement.GetProperty("title").GetString().Should().Be("Stories are temporarily unavailable");
        json.RootElement.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task RepeatedRequests_AreServedFromCache()
    {
        GivenStories(3);
        var client = _factory.CreateClient();

        await client.GetAsync("/api/stories", Ct);
        await client.GetAsync("/api/stories?page=2", Ct);
        await client.GetAsync("/api/stories/authors", Ct);

        _factory.HackerNews.NewStoriesRequests.Should().Be(1);
    }

    [Fact]
    public async Task AfterIdsCacheExpires_NewStoriesAppear()
    {
        await using var factory = new HackerNewsApiFactory { IdsCacheDuration = TimeSpan.FromSeconds(1) };
        factory.HackerNews.WithStory(1, "First").Publish();
        var client = factory.CreateClient();

        var before = await client.GetFromJsonAsync<PagedResult<StoryDto>>("/api/stories", Ct);
        factory.HackerNews.WithStory(2, "Second").Publish();
        var stillCached = await client.GetFromJsonAsync<PagedResult<StoryDto>>("/api/stories", Ct);
        await Task.Delay(TimeSpan.FromMilliseconds(1300), Ct);
        var after = await client.GetFromJsonAsync<PagedResult<StoryDto>>("/api/stories", Ct);

        before!.TotalCount.Should().Be(1);
        stillCached!.TotalCount.Should().Be(1, "the id list is still within its TTL");
        after!.Items.Select(s => s.Title).Should().Equal("Second", "First");
        factory.HackerNews.NewStoriesRequests.Should().Be(2);
    }

    [Fact]
    public async Task GetAuthors_ReturnsDistinctSortedAuthors()
    {
        _factory.HackerNews
            .WithStory(1, "a", by: "zed")
            .WithStory(2, "b", by: "alice")
            .WithStory(3, "c", by: "zed")
            .Publish();

        var authors = await _factory.CreateClient().GetFromJsonAsync<string[]>("/api/stories/authors", Ct);

        authors.Should().Equal("alice", "zed");
    }
}
