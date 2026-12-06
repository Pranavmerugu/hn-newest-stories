using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace HackerNews.Api.Configuration;

/// <summary>Per-client request budget for the stories API. Section: "RateLimiting".</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public const string PolicyName = "PerClientIp";

    /// <summary>
    /// Requests allowed per client within one <see cref="Window"/>. 120/min is generous for a person paging and
    /// typing (searches are debounced) but stops scripted hammering.
    /// </summary>
    [Range(1, 10_000)]
    public int PermitLimit { get; set; } = 120;

    /// <summary>Length of the fixed window after which the budget resets.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);
}

[OptionsValidator]
public sealed partial class RateLimitingOptionsValidator : IValidateOptions<RateLimitingOptions>;
