using System.ComponentModel;

namespace HackerNews.Infrastructure.HackerNews;

/// <summary>
/// Raw shape of <c>/v0/item/{id}.json</c>. Only the fields we use; anything absent stays default.
/// <para>
/// <c>[ImmutableObject(true)]</c> + <c>sealed</c> tells HybridCache the instance can be shared safely,
/// so L1 cache hits return the same object instead of deserializing a fresh copy each time (ADR-002).
/// </para>
/// </summary>
[ImmutableObject(true)]
public sealed record HnItem(
    long Id,
    string? Type,
    string? By,
    long Time,
    string? Title,
    string? Url,
    int Score,
    int Descendants,
    bool Deleted,
    bool Dead);
