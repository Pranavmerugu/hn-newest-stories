using System.Net;
using System.Text.Json;
using HackerNews.Api.IntegrationTests.Infrastructure;
using HackerNews.Application.Abstractions;
using HackerNews.Application.Common;
using HackerNews.Application.Stories;
using HackerNews.Application.Stories.GetNewestStories;
using Microsoft.Extensions.DependencyInjection;

namespace HackerNews.Api.IntegrationTests;

/// <summary>Cross-cutting behaviour: CORS, health, unexpected errors.</summary>
public sealed class PlatformTests : IAsyncDisposable
{
    private readonly HackerNewsApiFactory _factory = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact]
    public async Task Health_Returns200()
    {
        var response = await _factory.CreateClient().GetAsync("/health", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Cors_AllowsConfiguredOrigin()
    {
        _factory.HackerNews.Publish();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/stories");
        request.Headers.Add("Origin", HackerNewsApiFactory.AllowedOrigin);

        var response = await _factory.CreateClient().SendAsync(request, Ct);

        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(HackerNewsApiFactory.AllowedOrigin);
    }

    [Fact]
    public async Task Cors_IgnoresOtherOrigins()
    {
        _factory.HackerNews.Publish();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/stories");
        request.Headers.Add("Origin", "https://evil.test");

        var response = await _factory.CreateClient().SendAsync(request, Ct);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task UnexpectedException_Returns500ProblemWithoutInternals()
    {
        await using var factory = new HackerNewsApiFactory
        {
            ConfigureServices = services =>
            {
                var throwing = Substitute.For<IQueryHandler<GetNewestStoriesQuery, PagedResult<StoryDto>>>();
                throwing.HandleAsync(default!, default).ReturnsForAnyArgs<PagedResult<StoryDto>>(
                    _ => throw new InvalidOperationException("secret internal detail"));
                services.AddScoped(_ => throwing);
            },
        };

        var response = await factory.CreateClient().GetAsync("/api/stories", Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        body.Should().NotContain("secret internal detail").And.NotContain("InvalidOperationException");
        using var json = JsonDocument.Parse(body);
        json.RootElement.TryGetProperty("traceId", out _).Should().BeTrue();
    }
}
