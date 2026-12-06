using System.Globalization;
using HackerNews.Api.Constants;
using Microsoft.Extensions.Options;

namespace HackerNews.Api.Configuration;

/// <summary>Origins allowed to call the API from a browser (the Static Web App in production). Section: "Cors".</summary>
public sealed class FrontendCorsOptions
{
    public const string SectionName = "Cors";

    public const string PolicyName = "Frontend";

    public IReadOnlyList<string> AllowedOrigins { get; set; } = [];
}

/// <summary>Rejects origins that would never match a browser's Origin header (paths, trailing slashes, non-http schemes).</summary>
public sealed class FrontendCorsOptionsValidator : IValidateOptions<FrontendCorsOptions>
{
    public ValidateOptionsResult Validate(string? name, FrontendCorsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var invalid = options.AllowedOrigins.Where(origin => !IsValidOrigin(origin)).ToList();

        return invalid.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(string.Format(
                CultureInfo.InvariantCulture, ErrorMessages.InvalidCorsOrigins, string.Join(", ", invalid)));
    }

    private static bool IsValidOrigin(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && string.Equals(origin, uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
}
