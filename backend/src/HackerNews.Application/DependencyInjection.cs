using HackerNews.Application.Abstractions;
using HackerNews.Application.Common;
using HackerNews.Application.Stories;
using HackerNews.Application.Stories.GetAuthors;
using HackerNews.Application.Stories.GetNewestStories;
using Microsoft.Extensions.DependencyInjection;

namespace HackerNews.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the use-case handlers. Scoped = one instance per HTTP request, matching the lifetime
    /// of their <see cref="INewestStoriesSource"/> dependency (a captive-dependency-safe choice).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetNewestStoriesQuery, PagedResult<StoryDto>>, GetNewestStoriesHandler>();
        services.AddScoped<IQueryHandler<GetAuthorsQuery, IReadOnlyList<string>>, GetAuthorsHandler>();
        return services;
    }
}
