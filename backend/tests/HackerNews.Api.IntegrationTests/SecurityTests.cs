using System.Net;
using System.Text.Json;
using HackerNews.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace HackerNews.Api.IntegrationTests;

/// <summary>Rate limiting, security headers and HSTS.</summary>
public sealed class SecurityTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ExceedingTheRateLimit_Returns429ProblemWithRetryAfter()
    {
        await using var factory = new HackerNewsApiFactory { RateLimitPermitLimit = 2 };
        factory.HackerNews.WithStory(1, "One").Publish();
        var client = factory.CreateClient();

        var first = await client.GetAsync("/api/stories", Ct);
        var second = await client.GetAsync("/api/stories", Ct);
        var third = await client.GetAsync("/api/stories", Ct);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        third.Headers.RetryAfter!.Delta.Should().BePositive();
        third.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        using var json = JsonDocument.Parse(await third.Content.ReadAsStringAsync(Ct));
        json.RootElement.GetProperty("title").GetString().Should().Be("Too many requests");
    }

    [Fact]
    public async Task HealthProbes_AreNotRateLimited()
    {
        await using var factory = new HackerNewsApiFactory { RateLimitPermitLimit = 1 };
        var client = factory.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            (await client.GetAsync("/health", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }

    [Theory]
    [InlineData("/api/stories", HttpStatusCode.OK)]
    [InlineData("/api/stories?page=0", HttpStatusCode.BadRequest)]
    [InlineData("/no-such-route", HttpStatusCode.NotFound)]
    public async Task Responses_CarrySecurityHeaders(string url, HttpStatusCode expectedStatus)
    {
        await using var factory = new HackerNewsApiFactory();
        factory.HackerNews.Publish();

        var response = await factory.CreateClient().GetAsync(url, Ct);

        response.StatusCode.Should().Be(expectedStatus);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task ErrorResponses_FromTheExceptionHandler_KeepSecurityHeaders()
    {
        await using var factory = new HackerNewsApiFactory();
        factory.HackerNews.FailWith = HttpStatusCode.InternalServerError;

        var response = await factory.CreateClient().GetAsync("/api/stories", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task Https_InProduction_SendsHsts()
    {
        await using var factory = new HackerNewsApiFactory();
        // Not "localhost": ASP.NET Core never sends HSTS for localhost.
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://api.example.test") });

        var response = await client.GetAsync("/health", Ct);

        response.Headers.GetValues("Strict-Transport-Security").Single()
            .Should().Contain("max-age=31536000").And.Contain("includeSubDomains");
    }

    [Fact]
    public async Task PlainHttp_DoesNotSendHsts()
    {
        await using var factory = new HackerNewsApiFactory();

        var response = await factory.CreateClient().GetAsync("/health", Ct);

        response.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
    }

    [Fact]
    public async Task InvalidRateLimitSettings_FailStartup()
    {
        await using var factory = new HackerNewsApiFactory { RateLimitPermitLimit = 0 };

        var start = () => factory.CreateClient();

        start.Should().Throw<OptionsValidationException>().WithMessage("*PermitLimit*");
        await Task.CompletedTask;
    }

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        response.Headers.GetValues("X-Frame-Options").Should().Equal("DENY");
        response.Headers.GetValues("Referrer-Policy").Should().Equal("no-referrer");
        response.Headers.GetValues("Content-Security-Policy").Should().Equal("default-src 'none'; frame-ancestors 'none'");
    }
}
