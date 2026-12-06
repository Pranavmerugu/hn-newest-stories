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

    public static class RateLimiting
    {
        /// <summary>Shared bucket for requests whose client IP is unknown (e.g. in-process test hosts).</summary>
        public const string UnknownClientPartition = "unknown";
    }

    public static class SecurityHeaders
    {
        public const string NoSniff = "nosniff";
        public const string DenyFraming = "DENY";
        public const string ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
        public const string ReferrerPolicyHeader = "Referrer-Policy";
        public const string NoReferrer = "no-referrer";

        /// <summary>One year: the usual production value once HTTPS is known to work.</summary>
        public const int HstsMaxAgeDays = 365;
    }
}
