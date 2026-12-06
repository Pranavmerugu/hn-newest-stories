using HackerNews.Infrastructure.HackerNews;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.Tests;

public class HackerNewsOptionsTests
{
    private static ValidateOptionsResult Validate(HackerNewsOptions options) =>
        new HackerNewsOptionsValidator().Validate(name: null, options);

    [Fact]
    public void Defaults_AreValid() =>
        Validate(new HackerNewsOptions()).Succeeded.Should().BeTrue();

    [Theory]
    [InlineData("https://hacker-news.firebaseio.com/v0")] // missing trailing slash
    [InlineData("ftp://example.com/")]
    [InlineData("")]
    public void InvalidBaseUrl_Fails(string baseUrl) =>
        Validate(new HackerNewsOptions { BaseUrl = baseUrl }).Failed.Should().BeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    public void MaxStoriesOutOfRange_Fails(int maxStories) =>
        Validate(new HackerNewsOptions { MaxStories = maxStories }).Failed.Should().BeTrue();

    [Fact]
    public void InvalidNestedResilienceOption_Fails()
    {
        var options = new HackerNewsOptions { Resilience = { AttemptTimeout = TimeSpan.Zero } };

        var result = Validate(options);

        result.Failed.Should().BeTrue("[ValidateObjectMembers] must validate the nested Resilience section");
        result.FailureMessage.Should().Contain(nameof(HackerNewsResilienceOptions.AttemptTimeout));
    }

    [Fact]
    public void BindsFromConfiguration_AndRejectsInvalidValuesOnResolve()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["HackerNews:MaxStories"] = "50",
                ["HackerNews:IdsCacheDuration"] = "00:00:30",
                ["HackerNews:Resilience:MaxRetryAttempts"] = "0",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddHackerNewsOptions(configuration);
        using var provider = services.BuildServiceProvider();

        var act = () => provider.GetRequiredService<IOptions<HackerNewsOptions>>().Value;

        act.Should().Throw<OptionsValidationException>()
            .Which.Message.Should().Contain(nameof(HackerNewsResilienceOptions.MaxRetryAttempts));
    }

    [Fact]
    public void BindsValidConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["HackerNews:MaxStories"] = "50",
                ["HackerNews:IdsCacheDuration"] = "00:00:30",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddHackerNewsOptions(configuration);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<HackerNewsOptions>>().Value;

        options.MaxStories.Should().Be(50);
        options.IdsCacheDuration.Should().Be(TimeSpan.FromSeconds(30));
    }
}
