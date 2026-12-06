namespace HackerNews.Application.Abstractions;

/// <summary>
/// Handles one read-only use case. A deliberately tiny stand-in for a mediator (ADR-008): handlers are
/// resolved straight from DI by their closed interface, so there is no reflection-based dispatch.
/// </summary>
public interface IQueryHandler<in TQuery, TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
