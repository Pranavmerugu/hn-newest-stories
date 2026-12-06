using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using Defaults = HackerNews.Infrastructure.HackerNews.HackerNewsDefaults;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>Bound from the "HackerNews" configuration section and validated at startup.</summary>
public sealed class HackerNewsOptions
{
    public const string SectionName = "HackerNews";

    /// <summary>Must end with '/', otherwise relative paths like "item/1.json" replace the last segment.</summary>
    [Required]
    [RegularExpression(Defaults.BaseUrlPattern, ErrorMessage = "BaseUrl must be an absolute http(s) URL ending with '/'.")]
    public string BaseUrl { get; set; } = Defaults.BaseUrl;

    /// <summary>How many of the newest ids to load (the feed returns up to 500).</summary>
    [Range(Defaults.MaxStoriesMin, Defaults.MaxStoriesMax)]
    public int MaxStories { get; set; } = Defaults.MaxStories;

    /// <summary>Upper bound on concurrent item requests (ADR-004).</summary>
    [Range(Defaults.MaxDegreeOfParallelismMin, Defaults.MaxDegreeOfParallelismMax)]
    public int MaxDegreeOfParallelism { get; set; } = Defaults.MaxDegreeOfParallelism;

    /// <summary>Fill the cache in the background at startup so users don't pay for the cold load.</summary>
    public bool WarmUpOnStartup { get; set; } = Defaults.WarmUpOnStartup;

    /// <summary>Short TTL: new stories arrive constantly (ADR-003).</summary>
    [Range(typeof(TimeSpan), Defaults.IdsCacheDurationMin, Defaults.IdsCacheDurationMax)]
    public TimeSpan IdsCacheDuration { get; set; } = Defaults.IdsCacheDuration;

    /// <summary>Longer TTL: a story's details change slowly (ADR-003).</summary>
    [Range(typeof(TimeSpan), Defaults.ItemCacheDurationMin, Defaults.ItemCacheDurationMax)]
    public TimeSpan ItemCacheDuration { get; set; } = Defaults.ItemCacheDuration;

    [ValidateObjectMembers]
    public HackerNewsResilienceOptions Resilience { get; set; } = new();
}

/// <summary>Settings for the custom Polly pipeline (ADR-005).</summary>
public sealed class HackerNewsResilienceOptions
{
    /// <summary>Caps the whole call, including retries and backoff.</summary>
    [Range(typeof(TimeSpan), Defaults.Resilience.TotalRequestTimeoutMin, Defaults.Resilience.TotalRequestTimeoutMax)]
    public TimeSpan TotalRequestTimeout { get; set; } = Defaults.Resilience.TotalRequestTimeout;

    /// <summary>Caps a single attempt so one slow call can't consume the whole budget.</summary>
    [Range(typeof(TimeSpan), Defaults.Resilience.AttemptTimeoutMin, Defaults.Resilience.AttemptTimeoutMax)]
    public TimeSpan AttemptTimeout { get; set; } = Defaults.Resilience.AttemptTimeout;

    [Range(Defaults.Resilience.MaxRetryAttemptsMin, Defaults.Resilience.MaxRetryAttemptsMax)]
    public int MaxRetryAttempts { get; set; } = Defaults.Resilience.MaxRetryAttempts;

    /// <summary>Base delay for exponential backoff; jitter is added on top.</summary>
    [Range(typeof(TimeSpan), Defaults.Resilience.RetryBaseDelayMin, Defaults.Resilience.RetryBaseDelayMax)]
    public TimeSpan RetryBaseDelay { get; set; } = Defaults.Resilience.RetryBaseDelay;

    /// <summary>Open the circuit when this fraction of sampled calls fail.</summary>
    [Range(Defaults.Resilience.CircuitBreakerFailureRatioMin, Defaults.Resilience.CircuitBreakerFailureRatioMax)]
    public double CircuitBreakerFailureRatio { get; set; } = Defaults.Resilience.CircuitBreakerFailureRatio;

    /// <summary>Minimum calls in the sampling window before the failure ratio is evaluated.</summary>
    [Range(Defaults.Resilience.CircuitBreakerMinimumThroughputMin, Defaults.Resilience.CircuitBreakerMinimumThroughputMax)]
    public int CircuitBreakerMinimumThroughput { get; set; } = Defaults.Resilience.CircuitBreakerMinimumThroughput;

    [Range(typeof(TimeSpan), Defaults.Resilience.CircuitBreakerDurationMin, Defaults.Resilience.CircuitBreakerDurationMax)]
    public TimeSpan CircuitBreakerSamplingDuration { get; set; } = Defaults.Resilience.CircuitBreakerSamplingDuration;

    [Range(typeof(TimeSpan), Defaults.Resilience.CircuitBreakerDurationMin, Defaults.Resilience.CircuitBreakerDurationMax)]
    public TimeSpan CircuitBreakerBreakDuration { get; set; } = Defaults.Resilience.CircuitBreakerBreakDuration;
}

/// <summary>
/// Compile-time generated validator (no reflection). Unlike <c>ValidateDataAnnotations()</c>, it also validates
/// the nested <see cref="HackerNewsOptions.Resilience"/> object via [ValidateObjectMembers].
/// </summary>
[OptionsValidator]
public sealed partial class HackerNewsOptionsValidator : IValidateOptions<HackerNewsOptions>;
