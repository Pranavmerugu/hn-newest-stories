using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HackerNews.Api.IntegrationTests.Infrastructure;

/// <summary>In-memory stand-in for the HN API, plugged in as the HttpClient's primary handler.</summary>
public sealed partial class FakeHackerNewsServer : HttpMessageHandler
{
    private readonly ConcurrentDictionary<long, object?> _items = new();
    private int _newStoriesRequests;

    public IReadOnlyList<long> NewStoryIds { get; private set; } = [];

    /// <summary>When set, every request fails with this status.</summary>
    public HttpStatusCode? FailWith { get; set; }

    public int NewStoriesRequests => Volatile.Read(ref _newStoriesRequests);

    public FakeHackerNewsServer WithStory(long id, string title, string by = "alice", string? url = null, int score = 1, int comments = 0)
    {
        _items[id] = new { id, type = "story", by, time = 1_700_000_000 + id, title, url, score, descendants = comments };
        return this;
    }

    public FakeHackerNewsServer WithItem(long id, object? rawItem)
    {
        _items[id] = rawItem;
        return this;
    }

    /// <summary>Publishes the feed: every registered item, highest id (newest) first.</summary>
    public FakeHackerNewsServer Publish()
    {
        NewStoryIds = [.. _items.Keys.OrderDescending()];
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (FailWith is { } status)
        {
            return Task.FromResult(new HttpResponseMessage(status));
        }

        var path = request.RequestUri!.AbsolutePath;

        if (path.EndsWith("/newstories.json", StringComparison.Ordinal))
        {
            Interlocked.Increment(ref _newStoriesRequests);
            return Json(NewStoryIds);
        }

        var match = ItemPath().Match(path);
        return match.Success
            ? Json(_items.GetValueOrDefault(long.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)))
            : Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static Task<HttpResponseMessage> Json(object? body) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
        });

    [GeneratedRegex(@"/item/(\d+)\.json$")]
    private static partial Regex ItemPath();
}
