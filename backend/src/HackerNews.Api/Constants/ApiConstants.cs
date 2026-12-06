namespace HackerNews.Api.Constants;

public static class ApiConstants
{
    public static class ConfigurationKeys
    {
        /// <summary>Set automatically by Azure App Service when Application Insights is enabled.</summary>
        public const string ApplicationInsightsConnectionString = "APPLICATIONINSIGHTS_CONNECTION_STRING";
    }

    public static class StatusCodes
    {
        /// <summary>De facto "client closed request" status (nginx convention); not in the HTTP spec.</summary>
        public const int ClientClosedRequest = 499;
    }

    /// <summary>Retry-After hint sent with 503 responses.</summary>
    public const int ServiceUnavailableRetryAfterSeconds = 30;
}
