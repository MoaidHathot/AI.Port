using AI.Port.Abstractions.Sessions;

namespace AI.Port.Abstractions.Storage;

/// <summary>
/// Interface for session storage providers.
/// Implementations can persist sessions to various backends (memory, file, database, etc.).
/// </summary>
public interface ISessionStorage
{
    /// <summary>
    /// Saves or updates session metadata.
    /// </summary>
    /// <param name="session">The session info to save.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The saved session info.</returns>
    Task<SessionInfo> SaveSessionAsync(SessionInfo session, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets session metadata by ID.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The session info, or null if not found.</returns>
    Task<SessionInfo?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists sessions for an agent with optional filtering and pagination.
    /// </summary>
    /// <param name="agentName">The agent name to filter by.</param>
    /// <param name="options">Optional list options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The list result with sessions and pagination info.</returns>
    Task<SessionListResult> ListSessionsAsync(
        string agentName,
        SessionListOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a session and all its messages.
    /// </summary>
    /// <param name="sessionId">The session ID to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves messages to a session.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="messages">The messages to save.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SaveMessagesAsync(
        string sessionId,
        IEnumerable<SessionMessage> messages,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets messages from a session with optional filtering and pagination.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="options">Optional history options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The history result with messages and pagination info.</returns>
    Task<HistoryResult> GetMessagesAsync(
        string sessionId,
        HistoryOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific message by ID.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="messageId">The message ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The message, or null if not found.</returns>
    Task<SessionMessage?> GetMessageAsync(
        string sessionId,
        string messageId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the message count and updated timestamp for a session.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="messageCount">The new message count.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpdateSessionStatsAsync(
        string sessionId,
        int messageCount,
        CancellationToken cancellationToken = default);
}
