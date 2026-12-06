using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace HackerNews.Infrastructure.Tests;

/// <summary>
/// Replaces the network: records every request and answers via a test-supplied function.
/// Sits at the very bottom of the HttpClient pipeline, so the real resilience handlers run above it.
/// </summary>
internal sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    : HttpMessageHandler
{
    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        : this((request, _) => Task.FromResult(respond(request)))
    {
    }

    public ConcurrentQueue<Uri> Requests { get; } = new();

    public int CallCount => Requests.Count;

    public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    public static HttpResponseMessage Status(HttpStatusCode status) => new(status);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Enqueue(request.RequestUri!);
        return respond(request, cancellationToken);
    }
}
