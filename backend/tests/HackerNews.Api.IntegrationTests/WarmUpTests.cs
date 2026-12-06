using HackerNews.Api.IntegrationTests.Infrastructure;

namespace HackerNews.Api.IntegrationTests;

public sealed class WarmUpTests
{
    [Fact]
    public async Task WarmUpOnStartup_FillsCache_SoFirstRequestDoesNotCallHackerNewsAgain()
    {
        await using var factory = new HackerNewsApiFactory { WarmUpOnStartup = true };
        factory.HackerNews.WithStory(1, "Warm").Publish();
        var client = factory.CreateClient(); // starts the host, which starts the warm-up

        await WaitUntil(() => factory.HackerNews.NewStoriesRequests == 1);
        var response = await client.GetAsync("/api/stories", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        factory.HackerNews.NewStoriesRequests.Should().Be(1, "the request should be served from the warmed cache");
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!condition())
        {
            await Task.Delay(20, timeout.Token);
        }
    }
}
