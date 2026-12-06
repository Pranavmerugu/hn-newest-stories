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
        await httpClient.GetFromJsonAsync<long[]>("newstories.json", cancellationToken) ?? [];

    public Task<HnItem?> GetItemAsync(long id, CancellationToken cancellationToken) =>
        httpClient.GetFromJsonAsync<HnItem>(
            string.Create(CultureInfo.InvariantCulture, $"item/{id}.json"),
            cancellationToken);
}
