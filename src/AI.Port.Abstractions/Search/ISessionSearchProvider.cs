using AI.Port.Abstractions.Storage;

namespace AI.Port.Abstractions.Search;

/// <summary>
/// Interface for session search providers.
/// Implementations can provide different search strategies (keyword, semantic, etc.).
/// </summary>
public interface ISessionSearchProvider
{
    /// <summary>
    /// Searches messages within a session.
    /// </summary>
    /// <param name="sessionId">The session ID to search in.</param>
    /// <param name="query">The search query.</param>
    /// <param name="options">Optional search options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Messages matching the search query.</returns>
    Task<IReadOnlyList<SessionMessage>> SearchAsync(
        string sessionId,
        string query,
        SearchOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches messages across all sessions for an agent.
    /// </summary>
    /// <param name="agentName">The agent name.</param>
    /// <param name="query">The search query.</param>
    /// <param name="resourceId">Optional resource ID to filter by.</param>
    /// <param name="options">Optional search options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Messages matching the search query with their session IDs.</returns>
    Task<IReadOnlyList<SearchResult>> SearchAcrossSessionsAsync(
        string agentName,
        string query,
        string? resourceId = null,
        SearchOptions? options = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a search result with session context.
/// </summary>
public sealed class SearchResult
{
    /// <summary>
    /// Gets the session ID containing the message.
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// Gets the matching message.
    /// </summary>
    public required SessionMessage Message { get; init; }

    /// <summary>
    /// Gets the relevance score (if available).
    /// </summary>
    public double? Score { get; init; }
}
