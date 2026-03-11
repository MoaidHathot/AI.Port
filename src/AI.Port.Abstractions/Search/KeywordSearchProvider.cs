using AI.Port.Abstractions.Storage;

namespace AI.Port.Abstractions.Search;

/// <summary>
/// Default keyword-based search provider.
/// Performs case-insensitive substring matching on message content.
/// </summary>
public sealed class KeywordSearchProvider : ISessionSearchProvider
{
    private readonly ISessionStorage _storage;

    /// <summary>
    /// Creates a new keyword search provider.
    /// </summary>
    /// <param name="storage">The session storage to search.</param>
    public KeywordSearchProvider(ISessionStorage storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SessionMessage>> SearchAsync(
        string sessionId,
        string query,
        SearchOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);
        ArgumentNullException.ThrowIfNull(query);

        // Get all messages from the session
        var historyOptions = new Sessions.HistoryOptions
        {
            StartDate = options?.StartDate,
            EndDate = options?.EndDate,
            Role = options?.Role
        };

        var result = await _storage.GetMessagesAsync(sessionId, historyOptions, cancellationToken);
        var messages = result.Messages;

        // Filter by keyword (case-insensitive)
        var matching = messages
            .Where(m => m.Content.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Apply max results limit
        if (options?.MaxResults is > 0)
        {
            matching = matching.Take(options.MaxResults.Value).ToList();
        }

        return matching;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SearchResult>> SearchAcrossSessionsAsync(
        string agentName,
        string query,
        string? resourceId = null,
        SearchOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(agentName);
        ArgumentNullException.ThrowIfNull(query);

        // Get all sessions for the agent
        var listOptions = new Sessions.SessionListOptions
        {
            ResourceId = resourceId
        };

        var sessionsResult = await _storage.ListSessionsAsync(agentName, listOptions, cancellationToken);
        var results = new List<SearchResult>();

        foreach (var session in sessionsResult.Sessions)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var matches = await SearchAsync(session.SessionId, query, options, cancellationToken);
            foreach (var message in matches)
            {
                results.Add(new SearchResult
                {
                    SessionId = session.SessionId,
                    Message = message
                });
            }

            // Check if we've hit the max results limit
            if (options?.MaxResults is > 0 && results.Count >= options.MaxResults.Value)
            {
                results = results.Take(options.MaxResults.Value).ToList();
                break;
            }
        }

        return results;
    }
}
