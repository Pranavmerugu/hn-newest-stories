using System.Net;
using HackerNews.Infrastructure.HackerNews;

namespace HackerNews.Infrastructure.Tests;

public class HackerNewsApiClientTests
{
    private static readonly Uri BaseAddress = new("https://hn.test/v0/");

    private static (HackerNewsApiClient Client, StubHttpMessageHandler Handler) Create(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new StubHttpMessageHandler(respond);
        var client = new HackerNewsApiClient(new HttpClient(handler) { BaseAddress = BaseAddress });
        return (client, handler);
    }

    [Fact]
    public async Task GetNewStoryIds_RequestsNewStoriesEndpoint_AndParsesIds()
    {
        var (client, handler) = Create(_ => StubHttpMessageHandler.Json("[3,2,1]"));

        var ids = await client.GetNewStoryIdsAsync(TestContext.Current.CancellationToken);

        ids.Should().Equal(3L, 2L, 1L);
        handler.Requests.Should().ContainSingle().Which.Should().Be(new Uri("https://hn.test/v0/newstories.json"));
    }

    [Fact]
    public async Task GetNewStoryIds_JsonNull_ReturnsEmpty()
    {
        var (client, _) = Create(_ => StubHttpMessageHandler.Json("null"));

        var ids = await client.GetNewStoryIdsAsync(TestContext.Current.CancellationToken);

        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task GetItem_RequestsItemEndpoint_AndMapsHnFieldNames()
    {
        const string json = """
            {"by":"dhouston","descendants":71,"id":8863,"kids":[1,2],"score":111,"time":1175714200,
             "title":"My YC app: Dropbox","type":"story","url":"http://www.getdropbox.com/u/2/screencast.html"}
            """;
        var (client, handler) = Create(_ => StubHttpMessageHandler.Json(json));

        var item = await client.GetItemAsync(8863, TestContext.Current.CancellationToken);

        handler.Requests.Should().ContainSingle().Which.Should().Be(new Uri("https://hn.test/v0/item/8863.json"));
        item.Should().Be(new HnItem(
            Id: 8863,
            Type: "story",
            By: "dhouston",
            Time: 1175714200,
            Title: "My YC app: Dropbox",
            Url: "http://www.getdropbox.com/u/2/screencast.html",
            Score: 111,
            Descendants: 71,
            Deleted: false,
            Dead: false));
    }

    [Fact]
    public async Task GetItem_DeletedItemWithMissingFields_MapsDefaults()
    {
        var (client, _) = Create(_ => StubHttpMessageHandler.Json("""{"id":5,"deleted":true,"type":"story","time":1}"""));

        var item = await client.GetItemAsync(5, TestContext.Current.CancellationToken);

        item!.Deleted.Should().BeTrue();
        item.Title.Should().BeNull();
        item.By.Should().BeNull();
    }

    [Fact]
    public async Task GetItem_JsonNull_ReturnsNull()
    {
        var (client, _) = Create(_ => StubHttpMessageHandler.Json("null"));

        var item = await client.GetItemAsync(1, TestContext.Current.CancellationToken);

        item.Should().BeNull();
    }

    [Fact]
    public async Task NonSuccessStatus_Throws()
    {
        var (client, _) = Create(_ => StubHttpMessageHandler.Status(HttpStatusCode.InternalServerError));

        var act = () => client.GetItemAsync(1, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<HttpRequestException>();
    }
}
