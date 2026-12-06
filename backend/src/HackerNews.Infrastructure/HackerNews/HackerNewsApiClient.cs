using System.Globalization;
using System.Net.Http.Json;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>
/// Typed HttpClient for the HN API. Transport only: retries come from the HttpClientFactory pipeline,
/// caching from a decorator.
/// </summary>
public sealed class HackerNewsApiClient(HttpClient httpClient) : IHackerNewsApiClient
{
    // Web JSON defaults are case-insensitive ("by" -> By). Non-success status codes throw HttpRequestException.
    public async Task<IReadOnlyList<long>> GetNewStoryIdsAsync(CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<long[]>(HackerNewsConstants.Endpoints.NewStories, cancellationToken) ?? [];

    public Task<HnItem?> GetItemAsync(long id, CancellationToken cancellationToken) =>
        httpClient.GetFromJsonAsync<HnItem>(
            string.Format(CultureInfo.InvariantCulture, HackerNewsConstants.Endpoints.ItemFormat, id),
            cancellationToken);
}
