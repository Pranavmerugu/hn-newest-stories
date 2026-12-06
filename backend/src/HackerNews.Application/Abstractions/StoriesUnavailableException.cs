namespace HackerNews.Application.Abstractions;

/// <summary>
/// Thrown by an <see cref="INewestStoriesSource"/> when it cannot produce any stories (e.g. the
/// upstream feed is down and nothing is cached). Part of the port's contract, so the API can map it
/// to 503 without knowing which upstream failed or how.
/// </summary>
public sealed class StoriesUnavailableException : Exception
{
    public StoriesUnavailableException()
        : base("The newest stories are temporarily unavailable.")
    {
    }

    public StoriesUnavailableException(string message)
        : base(message)
    {
    }

    public StoriesUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
