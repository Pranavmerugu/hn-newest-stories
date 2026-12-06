using HackerNews.Application.Abstractions;
using HackerNews.Application.Common;
using HackerNews.Application.Stories;
using HackerNews.Application.Stories.GetNewestStories;
using Microsoft.Extensions.DependencyInjection;

namespace HackerNews.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the use-case handlers. Scoped = one per HTTP request, matching the lifetime of their
    /// <see cref="INewestStoriesSource"/> dependency (avoids a captive dependency).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetNewestStoriesQuery, PagedResult<StoryDto>>, GetNewestStoriesHandler>();
        return services;
    }
}
