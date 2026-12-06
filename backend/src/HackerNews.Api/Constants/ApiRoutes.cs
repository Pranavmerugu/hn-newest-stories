namespace HackerNews.Api.Constants;

public static class ApiRoutes
{
    public const string Health = "/health";

    public static class Stories
    {
        public const string Group = "/api/stories";
        public const string List = "/";
        public const string Authors = "/authors";

        public const string Tag = "Stories";
        public const string ListEndpointName = "GetNewestStories";
        public const string AuthorsEndpointName = "GetAuthors";
    }
}
