using System.Net;
using HackerNews.Infrastructure.HackerNews;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace HackerNews.Infrastructure.Tests;

/// <summary>
/// Exercises the real registration (typed client + custom pipeline) with only the network replaced.
/// Delays and timeouts are shrunk so the suite stays fast.
/// </summary>
public sealed class HackerNewsResilienceTests : IDisposable
{
    private const string ItemJson = """{"id":1,"type":"story","by":"a","time":1,"title":"t"}""";

    private ServiceProvider? _provider;

    private static HackerNewsOptions FastOptions(Action<HackerNewsResilienceOptions>? tweak = null)
    {
        var options = new HackerNewsOptions
        {
            BaseUrl = "https://hn.test/v0/",
            Resilience = new HackerNewsResilienceOptions
            {
                TotalRequestTimeout = TimeSpan.FromSeconds(5),
                AttemptTimeout = TimeSpan.FromMilliseconds(200),
                MaxRetryAttempts = 3,
                RetryBaseDelay = TimeSpan.Zero,
                CircuitBreakerMinimumThroughput = 100, // effectively off unless a test lowers it
            },
        };
        tweak?.Invoke(options.Resilience);
        return options;
    }

    private HackerNewsApiClient CreateClient(HackerNewsOptions options, StubHttpMessageHandler handler)
    {
        var services = new ServiceCollection();
        services.AddSingleton(Options.Create(options));
        services.AddHackerNewsHttpClient().ConfigurePrimaryHttpMessageHandler(() => handler);
        _provider = services.BuildServiceProvider();
        return _provider.GetRequiredService<HackerNewsApiClient>();
    }

    public void Dispose() => _provider?.Dispose();

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task TransientStatus_IsRetried_ThenSucceeds(HttpStatusCode transient)
    {
        var responses = new Queue<HttpResponseMessage>([StubHttpMessageHandler.Status(transient), StubHttpMessageHandler.Json(ItemJson)]);
        var handler = new StubHttpMessageHandler(_ => responses.Dequeue());
        var client = CreateClient(FastOptions(), handler);

        var item = await client.GetItemAsync(1, TestContext.Current.CancellationToken);

        item!.Id.Should().Be(1);
        handler.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task NotFound_IsNotRetried()
    {
        var handler = new StubHttpMessageHandler(_ => StubHttpMessageHandler.Status(HttpStatusCode.NotFound));
        var client = CreateClient(FastOptions(), handler);

        var act = () => client.GetItemAsync(1, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<HttpRequestException>();
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task PersistentFailure_StopsAfterMaxRetries()
    {
        var handler = new StubHttpMessageHandler(_ => StubHttpMessageHandler.Status(HttpStatusCode.BadGateway));
        var client = CreateClient(FastOptions(r => r.MaxRetryAttempts = 2), handler);

        var act = () => client.GetItemAsync(1, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<HttpRequestException>();
        handler.CallCount.Should().Be(3, "1 initial attempt + 2 retries");
    }

    [Fact]
    public async Task HungAttempt_TimesOut_AndIsRetried()
    {
        var calls = 0;
        var handler = new StubHttpMessageHandler(async (_, ct) =>
        {
            if (Interlocked.Increment(ref calls) == 1)
            {
                await Task.Delay(Timeout.Infinite, ct); // cancelled by the attempt timeout
            }

            return StubHttpMessageHandler.Json(ItemJson);
        });
        var client = CreateClient(FastOptions(), handler);

        var item = await client.GetItemAsync(1, TestContext.Current.CancellationToken);

        item.Should().NotBeNull();
        handler.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task TotalTimeout_BoundsTheWholeCall()
    {
        var handler = new StubHttpMessageHandler(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return StubHttpMessageHandler.Json(ItemJson);
        });
        var client = CreateClient(
            FastOptions(r =>
            {
                r.TotalRequestTimeout = TimeSpan.FromMilliseconds(300);
                r.AttemptTimeout = TimeSpan.FromSeconds(10);
            }),
            handler);

        var act = () => client.GetItemAsync(1, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<TimeoutRejectedException>())
            .Which.Timeout.Should().Be(TimeSpan.FromMilliseconds(300));
    }

    [Fact]
    public async Task RepeatedFailures_OpenTheCircuit_AndLaterCallsFailFastWithoutNetwork()
    {
        var handler = new StubHttpMessageHandler(_ => StubHttpMessageHandler.Status(HttpStatusCode.InternalServerError));
        var client = CreateClient(
            FastOptions(r =>
            {
                r.MaxRetryAttempts = 1;
                r.CircuitBreakerMinimumThroughput = 2;
                r.CircuitBreakerFailureRatio = 0.5;
                r.CircuitBreakerBreakDuration = TimeSpan.FromMinutes(1);
            }),
            handler);

        // First call: initial attempt + 1 retry, both fail -> breaker sees 2/2 failures and opens.
        await FluentActions.Awaiting(() => client.GetItemAsync(1, TestContext.Current.CancellationToken))
            .Should().ThrowAsync<HttpRequestException>();
        var callsBeforeOpen = handler.CallCount;

        var act = () => client.GetItemAsync(1, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<BrokenCircuitException>();
        handler.CallCount.Should().Be(callsBeforeOpen, "an open circuit must not touch the network");
    }
}
