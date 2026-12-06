using HackerNews.Domain;

namespace HackerNews.Application.Abstractions;

/// <summary>
/// Port to wherever the newest stories come from. Implemented in Infrastructure (HN API + cache);
/// the Application layer never sees HTTP or caching concerns.
/// </summary>
public interface INewestStoriesSource
{
    /// <summary>
    /// Returns the current snapshot of displayable stories, newest first.
    /// </summary>
    Task<IReadOnlyList<Story>> GetNewestAsync(CancellationToken cancellationToken);
}
