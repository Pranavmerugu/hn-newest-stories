using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>Bound from the "HackerNews" configuration section; validated at startup.</summary>
public sealed class HackerNewsOptions
{
    public const string SectionName = "HackerNews";

    /// <summary>Must end with '/', otherwise relative paths like "item/1.json" replace the last segment.</summary>
    [Required]
    [RegularExpression("^https?://.+/$", ErrorMessage = "BaseUrl must be an absolute http(s) URL ending with '/'.")]
    public string BaseUrl { get; set; } = "https://hacker-news.firebaseio.com/v0/";

    /// <summary>How many of the newest ids to load (the feed itself returns up to 500).</summary>
    [Range(1, 500)]
    public int MaxStories { get; set; } = 200;

    /// <summary>Upper bound on concurrent item requests to the HN API (ADR-004).</summary>
    [Range(1, 50)]
    public int MaxDegreeOfParallelism { get; set; } = 10;

    /// <summary>TTL of the newest-ids list: short, because new stories arrive constantly (ADR-003).</summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan IdsCacheDuration { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>TTL of each item: longer, because a story's details change slowly (ADR-003).</summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan ItemCacheDuration { get; set; } = TimeSpan.FromMinutes(10);

    [ValidateObjectMembers]
    public HackerNewsResilienceOptions Resilience { get; set; } = new();
}

/// <summary>Knobs for the custom Polly pipeline (ADR-005).</summary>
public sealed class HackerNewsResilienceOptions
{
    /// <summary>Caps the whole call including all retries.</summary>
    [Range(typeof(TimeSpan), "00:00:00.100", "00:05:00")]
    public TimeSpan TotalRequestTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Caps a single attempt so one slow call can't eat the whole budget.</summary>
    [Range(typeof(TimeSpan), "00:00:00.010", "00:01:00")]
    public TimeSpan AttemptTimeout { get; set; } = TimeSpan.FromSeconds(3);

    [Range(1, 10)]
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>Base delay for exponential backoff (jitter is added on top).</summary>
    [Range(typeof(TimeSpan), "00:00:00", "00:00:30")]
    public TimeSpan RetryBaseDelay { get; set; } = TimeSpan.FromMilliseconds(200);

    /// <summary>Open the circuit when this fraction of calls in the sampling window fail.</summary>
    [Range(0.01, 1.0)]
    public double CircuitBreakerFailureRatio { get; set; } = 0.5;

    /// <summary>Don't judge the failure ratio until at least this many calls were sampled.</summary>
    [Range(2, 1000)]
    public int CircuitBreakerMinimumThroughput { get; set; } = 20;

    [Range(typeof(TimeSpan), "00:00:00.500", "00:10:00")]
    public TimeSpan CircuitBreakerSamplingDuration { get; set; } = TimeSpan.FromSeconds(30);

    [Range(typeof(TimeSpan), "00:00:00.500", "00:10:00")]
    public TimeSpan CircuitBreakerBreakDuration { get; set; } = TimeSpan.FromSeconds(15);
}

/// <summary>
/// Compile-time generated validator (no reflection). Unlike <c>ValidateDataAnnotations()</c>, it also
/// validates the nested <see cref="HackerNewsOptions.Resilience"/> object via [ValidateObjectMembers].
/// </summary>
[OptionsValidator]
public sealed partial class HackerNewsOptionsValidator : IValidateOptions<HackerNewsOptions>;
