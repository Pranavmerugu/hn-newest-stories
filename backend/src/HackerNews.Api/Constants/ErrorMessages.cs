namespace HackerNews.Api.Constants;

/// <summary>Client-facing ProblemDetails text. Deliberately generic: internal details stay in the logs.</summary>
public static class ErrorMessages
{
    public const string StoriesUnavailableTitle = "Stories are temporarily unavailable";
    public const string StoriesUnavailableDetail = "Hacker News could not be reached. Please try again shortly.";

    public const string UnexpectedErrorTitle = "An unexpected error occurred";

    public const string TooManyRequestsTitle = "Too many requests";
    public const string TooManyRequestsDetail = "You are sending requests too quickly. Please wait a moment and try again.";

    public const string InvalidCorsOrigins =
        "Cors:AllowedOrigins must be scheme://host[:port] with no path or trailing slash. Invalid: {0}";
}
