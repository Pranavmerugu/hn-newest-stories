using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>
/// Custom Polly v8 pipeline for the HN HttpClient (ADR-005). Strategies run outermost → innermost:
/// <code>
///   total timeout ─► retry ─► circuit breaker ─► attempt timeout ─► HTTP call
/// </code>
/// Why this order:
/// <list type="bullet">
///   <item><b>Total timeout outermost</b> bounds worst-case latency across all retries and backoff delays.</item>
///   <item><b>Retry outside the breaker</b> so every attempt is recorded by the breaker, and an open circuit
///         short-circuits immediately (BrokenCircuitException is not treated as transient, so it isn't retried).</item>
///   <item><b>Attempt timeout innermost</b> so a single hung call becomes a TimeoutRejectedException that
///         the retry strategy can handle with a fresh attempt.</item>
/// </list>
/// </summary>
public static class HackerNewsResilience
{
    public static void Configure(ResiliencePipelineBuilder<HttpResponseMessage> builder, HackerNewsResilienceOptions options)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(options);

        builder
            .AddTimeout(new HttpTimeoutStrategyOptions
            {
                Name = HackerNewsConstants.Resilience.TotalTimeoutStrategy,
                Timeout = options.TotalRequestTimeout,
            })
            // HttpRetryStrategyOptions' default ShouldHandle treats as transient: HttpRequestException,
            // TimeoutRejectedException, 5xx, 408 and 429 (honouring Retry-After). 4xx like 404 aren't retried.
            .AddRetry(new HttpRetryStrategyOptions
            {
                Name = HackerNewsConstants.Resilience.RetryStrategy,
                MaxRetryAttempts = options.MaxRetryAttempts,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true, // spreads retries out so concurrent callers don't retry in lockstep
                Delay = options.RetryBaseDelay,
            })
            .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                Name = HackerNewsConstants.Resilience.CircuitBreakerStrategy,
                FailureRatio = options.CircuitBreakerFailureRatio,
                MinimumThroughput = options.CircuitBreakerMinimumThroughput,
                SamplingDuration = options.CircuitBreakerSamplingDuration,
                BreakDuration = options.CircuitBreakerBreakDuration,
            })
            .AddTimeout(new HttpTimeoutStrategyOptions
            {
                Name = HackerNewsConstants.Resilience.AttemptTimeoutStrategy,
                Timeout = options.AttemptTimeout,
            });
    }
}
