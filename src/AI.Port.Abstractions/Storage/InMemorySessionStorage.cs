using System.Collections.Concurrent;
using AI.Port.Abstractions.Sessions;

namespace AI.Port.Abstractions.Storage;

/// <summary>
/// In-memory session storage implementation.
/// Sessions are stored for the lifetime of the process.
/// </summary>
public sealed class InMemorySessionStorage : ISessionStorage
{
    private readonly ConcurrentDictionary<string, SessionData> _sessions = new();

    private sealed class SessionData
    {
        public required SessionInfo Info { get; set; }
        public List<SessionMessage> Messages { get; } = [];
        public readonly object Lock = new();
    }

    /// <inheritdoc />
    public Task<SessionInfo> SaveSessionAsync(SessionInfo session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        var data = _sessions.GetOrAdd(session.SessionId, _ => new SessionData
        {
            Info = session
        });

        lock (data.Lock)
        {
            data.Info = session;
        }

        return Task.FromResult(session);
    }

    /// <inheritdoc />
    public Task<SessionInfo?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);

        if (_sessions.TryGetValue(sessionId, out var data))
        {
            lock (data.Lock)
            {
                return Task.FromResult<SessionInfo?>(data.Info);
            }
        }

        return Task.FromResult<SessionInfo?>(null);
    }

    /// <inheritdoc />
    public Task<SessionListResult> ListSessionsAsync(
        string agentName,
        SessionListOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(agentName);

        var sessions = _sessions.Values
            .Select(d =>
            {
                lock (d.Lock) { return d.Info; }
            })
            .Where(s => s.AgentName == agentName);

        // Filter by resource ID
        if (options?.ResourceId is not null)
        {
            sessions = sessions.Where(s => s.ResourceId == options.ResourceId);
        }

        // Filter by metadata
        if (options?.MetadataFilter is not null)
        {
            sessions = sessions.Where(s => MatchesMetadata(s.Metadata, options.MetadataFilter));
        }

        // Sort
        sessions = (options?.SortOrder ?? SessionSortOrder.UpdatedDescending) switch
        {
            SessionSortOrder.CreatedAscending => sessions.OrderBy(s => s.CreatedAt),
            SessionSortOrder.CreatedDescending => sessions.OrderByDescending(s => s.CreatedAt),
            SessionSortOrder.UpdatedAscending => sessions.OrderBy(s => s.UpdatedAt),
            SessionSortOrder.UpdatedDescending => sessions.OrderByDescending(s => s.UpdatedAt),
            _ => sessions.OrderByDescending(s => s.UpdatedAt)
        };

        var list = sessions.ToList();
        var totalCount = list.Count;

        // Paginate
        if (options?.Page is >= 0 && options?.PerPage is > 0)
        {
            var skip = options.Page.Value * options.PerPage.Value;
            list = list.Skip(skip).Take(options.PerPage.Value).ToList();
        }

        return Task.FromResult(new SessionListResult
        {
            Sessions = list,
            HasMore = options?.Page is not null && options?.PerPage is not null &&
                      (options.Page.Value + 1) * options.PerPage.Value < totalCount,
            TotalCount = totalCount
        });
    }

    /// <inheritdoc />
    public Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);
        _sessions.TryRemove(sessionId, out _);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SaveMessagesAsync(
        string sessionId,
        IEnumerable<SessionMessage> messages,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);
        ArgumentNullException.ThrowIfNull(messages);

        if (!_sessions.TryGetValue(sessionId, out var data))
        {
            throw new InvalidOperationException($"Session '{sessionId}' not found.");
        }

        lock (data.Lock)
        {
            data.Messages.AddRange(messages);
            data.Info = data.Info with
            {
                MessageCount = data.Messages.Count,
                UpdatedAt = DateTimeOffset.UtcNow
            };
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<HistoryResult> GetMessagesAsync(
        string sessionId,
        HistoryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);

        if (!_sessions.TryGetValue(sessionId, out var data))
        {
            return Task.FromResult(new HistoryResult
            {
                Messages = [],
                HasMore = false,
                TotalCount = 0
            });
        }

        List<SessionMessage> messages;
        lock (data.Lock)
        {
            messages = data.Messages.ToList();
        }

        IEnumerable<SessionMessage> filtered = messages;

        // Filter by date range
        if (options?.StartDate is not null)
        {
            filtered = filtered.Where(m => m.Timestamp >= options.StartDate.Value);
        }
        if (options?.EndDate is not null)
        {
            filtered = filtered.Where(m => m.Timestamp <= options.EndDate.Value);
        }

        // Filter by role
        if (options?.Role is not null)
        {
            filtered = filtered.Where(m => m.Role == options.Role.Value);
        }

        var list = filtered.ToList();
        var totalCount = list.Count;

        // Paginate
        if (options?.Page is >= 0 && options?.PerPage is > 0)
        {
            var skip = options.Page.Value * options.PerPage.Value;
            list = list.Skip(skip).Take(options.PerPage.Value).ToList();
        }

        return Task.FromResult(new HistoryResult
        {
            Messages = list,
            HasMore = options?.Page is not null && options?.PerPage is not null &&
                      (options.Page.Value + 1) * options.PerPage.Value < totalCount,
            TotalCount = totalCount
        });
    }

    /// <inheritdoc />
    public Task<SessionMessage?> GetMessageAsync(
        string sessionId,
        string messageId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);
        ArgumentNullException.ThrowIfNull(messageId);

        if (!_sessions.TryGetValue(sessionId, out var data))
        {
            return Task.FromResult<SessionMessage?>(null);
        }

        lock (data.Lock)
        {
            var message = data.Messages.FirstOrDefault(m => m.MessageId == messageId);
            return Task.FromResult(message);
        }
    }

    /// <inheritdoc />
    public Task UpdateSessionStatsAsync(
        string sessionId,
        int messageCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);

        if (_sessions.TryGetValue(sessionId, out var data))
        {
            lock (data.Lock)
            {
                data.Info = data.Info with
                {
                    MessageCount = messageCount,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
            }
        }

        return Task.CompletedTask;
    }

    private static bool MatchesMetadata(
        IReadOnlyDictionary<string, object>? sessionMetadata,
        IReadOnlyDictionary<string, object> filter)
    {
        if (sessionMetadata is null)
            return false;

        foreach (var (key, value) in filter)
        {
            if (!sessionMetadata.TryGetValue(key, out var sessionValue))
                return false;

            if (!Equals(sessionValue, value))
                return false;
        }

        return true;
    }
}
