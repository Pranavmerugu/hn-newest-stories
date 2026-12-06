using HackerNews.Api.Constants;
using HackerNews.Application.Abstractions;
using HackerNews.Application.Common;
using HackerNews.Application.Stories;
using HackerNews.Application.Stories.GetAuthors;
using HackerNews.Application.Stories.GetNewestStories;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HackerNews.Api.Endpoints;

public static class StoriesEndpoints
{
    public static IEndpointRouteBuilder MapStoriesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.Stories.Group)
            .WithTags(ApiRoutes.Stories.Tag)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet(ApiRoutes.Stories.List, GetStoriesAsync)
            .WithName(ApiRoutes.Stories.ListEndpointName)
            .WithSummary("Pages through the newest stories, optionally finding by title and filtering by author.")
            .ProducesValidationProblem();

        group.MapGet(ApiRoutes.Stories.Authors, GetAuthorsAsync)
            .WithName(ApiRoutes.Stories.AuthorsEndpointName)
            .WithSummary("Lists the distinct authors of the newest stories, for the author filter.");

        return app;
    }

    private static async Task<Ok<PagedResult<StoryDto>>> GetStoriesAsync(
        [AsParameters] GetStoriesRequest request,
        IQueryHandler<GetNewestStoriesQuery, PagedResult<StoryDto>> handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(request.ToQuery(), cancellationToken));

    private static async Task<Ok<IReadOnlyList<string>>> GetAuthorsAsync(
        IQueryHandler<GetAuthorsQuery, IReadOnlyList<string>> handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(new GetAuthorsQuery(), cancellationToken));
}
