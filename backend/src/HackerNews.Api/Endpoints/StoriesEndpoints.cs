using HackerNews.Api.Configuration;
using HackerNews.Api.Constants;
using HackerNews.Application.Abstractions;
using HackerNews.Application.Common;
using HackerNews.Application.Stories;
using HackerNews.Application.Stories.GetNewestStories;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HackerNews.Api.Endpoints;

public static class StoriesEndpoints
{
    public static IEndpointRouteBuilder MapStoriesEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup(ApiRoutes.Stories.Group)
            .WithTags(ApiRoutes.Stories.Tag)
            .RequireRateLimiting(RateLimitingOptions.PolicyName)
            .MapGet(ApiRoutes.Stories.List, GetStoriesAsync)
            .WithName(ApiRoutes.Stories.ListEndpointName)
            .WithSummary("Pages through the newest stories, optionally searching titles.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<Ok<PagedResult<StoryDto>>> GetStoriesAsync(
        [AsParameters] GetStoriesRequest request,
        IQueryHandler<GetNewestStoriesQuery, PagedResult<StoryDto>> handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(request.ToQuery(), cancellationToken));
}
