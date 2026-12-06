namespace HackerNews.Infrastructure.HackerNews;

/// <summary>
/// Default values and allowed ranges for <see cref="HackerNewsOptions"/>. Defaults apply when configuration
/// omits a setting; ranges are enforced at startup. TimeSpan ranges are strings because attributes need constants.
/// </summary>
public static class HackerNewsDefaults
{
    public const string BaseUrl = "https://hacker-news.firebaseio.com/v0/";
    public const string BaseUrlPattern = "^https?://.+/$";

    public const int MaxStories = 200;
    public const int MaxStoriesMin = 1;
    public const int MaxStoriesMax = 500;

    /// <summary>25 measured ~3.7 s for a cold 200-item load vs ~7.8 s at 10, while staying polite to HN.</summary>
    public const int MaxDegreeOfParallelism = 25;
    public const int MaxDegreeOfParallelismMin = 1;
    public const int MaxDegreeOfParallelismMax = 50;

    public const bool WarmUpOnStartup = true;

    public static readonly TimeSpan IdsCacheDuration = TimeSpan.FromSeconds(60);
    public const string IdsCacheDurationMin = "00:00:01";
    public const string IdsCacheDurationMax = "01:00:00";

    public static readonly TimeSpan ItemCacheDuration = TimeSpan.FromMinutes(10);
    public const string ItemCacheDurationMin = "00:00:01";
    public const string ItemCacheDurationMax = "1.00:00:00";

    public static class Resilience
    {
        public static readonly TimeSpan TotalRequestTimeout = TimeSpan.FromSeconds(10);
        public const string TotalRequestTimeoutMin = "00:00:00.100";
        public const string TotalRequestTimeoutMax = "00:05:00";

        public static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(3);
        public const string AttemptTimeoutMin = "00:00:00.010";
        public const string AttemptTimeoutMax = "00:01:00";

        public const int MaxRetryAttempts = 3;
        public const int MaxRetryAttemptsMin = 1;
        public const int MaxRetryAttemptsMax = 10;

        public static readonly TimeSpan RetryBaseDelay = TimeSpan.FromMilliseconds(200);
        public const string RetryBaseDelayMin = "00:00:00";
        public const string RetryBaseDelayMax = "00:00:30";

        public const double CircuitBreakerFailureRatio = 0.5;
        public const double CircuitBreakerFailureRatioMin = 0.01;
        public const double CircuitBreakerFailureRatioMax = 1.0;

        public const int CircuitBreakerMinimumThroughput = 20;
        public const int CircuitBreakerMinimumThroughputMin = 2;
        public const int CircuitBreakerMinimumThroughputMax = 1000;

        public static readonly TimeSpan CircuitBreakerSamplingDuration = TimeSpan.FromSeconds(30);
        public static readonly TimeSpan CircuitBreakerBreakDuration = TimeSpan.FromSeconds(15);
        public const string CircuitBreakerDurationMin = "00:00:00.500";
        public const string CircuitBreakerDurationMax = "00:10:00";
    }
}
