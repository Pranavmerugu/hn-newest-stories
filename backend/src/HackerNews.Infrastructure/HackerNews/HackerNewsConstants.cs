namespace HackerNews.Infrastructure.HackerNews;

public static class HackerNewsConstants
{
    public static class Endpoints
    {
        public const string NewStories = "newstories.json";

        /// <summary>Format with the item id.</summary>
        public const string ItemFormat = "item/{0}.json";
    }

    public static class ItemTypes
    {
        public const string Story = "story";
    }

    public static class CacheKeys
    {
        public const string NewStoryIds = "hn:newstories";
        public const string ItemPrefix = "hn:item:";
    }

    public static class Resilience
    {
        public const string PipelineName = "hacker-news";
        public const string TotalTimeoutStrategy = "total-timeout";
        public const string RetryStrategy = "retry";
        public const string CircuitBreakerStrategy = "circuit-breaker";
        public const string AttemptTimeoutStrategy = "attempt-timeout";
    }
}
