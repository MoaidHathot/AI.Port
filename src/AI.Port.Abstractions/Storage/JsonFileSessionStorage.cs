using System.Text.Json;
using System.Text.Json.Serialization;
using AI.Port.Abstractions.Sessions;

namespace AI.Port.Abstractions.Storage;

/// <summary>
/// File-based session storage that persists to JSON files.
/// Each session is stored as a separate JSON file in the specified directory.
/// </summary>
public sealed class JsonFileSessionStorage : ISessionStorage
{
    private readonly string _directoryPath;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>
    /// Creates a new JSON file session storage.
    /// </summary>
    /// <param name="directoryPath">The directory to store session files in.</param>
    public JsonFileSessionStorage(string directoryPath)
    {
        _directoryPath = directoryPath ?? throw new ArgumentNullException(nameof(directoryPath));
        Directory.CreateDirectory(_directoryPath);

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };
    }

    private string GetSessionFilePath(string sessionId) =>
        Path.Combine(_directoryPath, $"{SanitizeFileName(sessionId)}.json");

    private static string SanitizeFileName(string fileName) =>
        string.Join("_", fileName.Split(Path.GetInvalidFileNameChars()));

    private sealed class SessionFile
    {
        public required SessionInfoDto Info { get; set; }
        public List<SessionMessageDto> Messages { get; set; } = [];
    }

    private sealed class SessionInfoDto
    {
        public required string SessionId { get; set; }
        public required string AgentName { get; set; }
        public string? ResourceId { get; set; }
        public string? Title { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
        public int MessageCount { get; set; }

        public SessionInfo ToSessionInfo() => new()
        {
            SessionId = SessionId,
            AgentName = AgentName,
            ResourceId = ResourceId,
            Title = Title,
            Metadata = Metadata,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt,
            MessageCount = MessageCount
        };

        public static SessionInfoDto FromSessionInfo(SessionInfo info) => new()
        {
            SessionId = info.SessionId,
            AgentName = info.AgentName,
            ResourceId = info.ResourceId,
            Title = info.Title,
            Metadata = info.Metadata?.ToDictionary(kv => kv.Key, kv => kv.Value),
            CreatedAt = info.CreatedAt,
            UpdatedAt = info.UpdatedAt,
            MessageCount = info.MessageCount
        };
    }

    private sealed class SessionMessageDto
    {
        public required string MessageId { get; set; }
        public required SessionMessageRole Role { get; set; }
        public required string Content { get; set; }
        public DateTimeOffset Timestamp { get; set; }

        public SessionMessage ToSessionMessage() => new()
        {
            MessageId = MessageId,
            Role = Role,
            Content = Content,
            Timestamp = Timestamp
        };

        public static SessionMessageDto FromSessionMessage(SessionMessage msg) => new()
        {
            MessageId = msg.MessageId,
            Role = msg.Role,
            Content = msg.Content,
            Timestamp = msg.Timestamp
        };
    }

    private async Task<SessionFile?> ReadSessionFileAsync(string sessionId, CancellationToken cancellationToken)
    {
        var filePath = GetSessionFilePath(sessionId);
        if (!File.Exists(filePath))
            return null;

        var json = await File.ReadAllTextAsync(filePath, cancellationToken);
        return JsonSerializer.Deserialize<SessionFile>(json, _jsonOptions);
    }

    private async Task WriteSessionFileAsync(SessionFile file, CancellationToken cancellationToken)
    {
        var filePath = GetSessionFilePath(file.Info.SessionId);
        var json = JsonSerializer.Serialize(file, _jsonOptions);
        await File.WriteAllTextAsync(filePath, json, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SessionInfo> SaveSessionAsync(SessionInfo session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var existing = await ReadSessionFileAsync(session.SessionId, cancellationToken);
            var file = existing ?? new SessionFile { Info = SessionInfoDto.FromSessionInfo(session) };
            file.Info = SessionInfoDto.FromSessionInfo(session);

            await WriteSessionFileAsync(file, cancellationToken);
            return session;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<SessionInfo?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var file = await ReadSessionFileAsync(sessionId, cancellationToken);
            return file?.Info.ToSessionInfo();
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<SessionListResult> ListSessionsAsync(
        string agentName,
        SessionListOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(agentName);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var sessions = new List<SessionInfo>();

            if (Directory.Exists(_directoryPath))
            {
                foreach (var filePath in Directory.GetFiles(_directoryPath, "*.json"))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var json = await File.ReadAllTextAsync(filePath, cancellationToken);
                        var file = JsonSerializer.Deserialize<SessionFile>(json, _jsonOptions);
                        if (file?.Info.AgentName == agentName)
                        {
                            sessions.Add(file.Info.ToSessionInfo());
                        }
                    }
                    catch (JsonException)
                    {
                        // Skip invalid files
                    }
                }
            }

            IEnumerable<SessionInfo> filtered = sessions;

            // Filter by resource ID
            if (options?.ResourceId is not null)
            {
                filtered = filtered.Where(s => s.ResourceId == options.ResourceId);
            }

            // Filter by metadata
            if (options?.MetadataFilter is not null)
            {
                filtered = filtered.Where(s => MatchesMetadata(s.Metadata, options.MetadataFilter));
            }

            // Sort
            filtered = (options?.SortOrder ?? SessionSortOrder.UpdatedDescending) switch
            {
                SessionSortOrder.CreatedAscending => filtered.OrderBy(s => s.CreatedAt),
                SessionSortOrder.CreatedDescending => filtered.OrderByDescending(s => s.CreatedAt),
                SessionSortOrder.UpdatedAscending => filtered.OrderBy(s => s.UpdatedAt),
                SessionSortOrder.UpdatedDescending => filtered.OrderByDescending(s => s.UpdatedAt),
                _ => filtered.OrderByDescending(s => s.UpdatedAt)
            };

            var list = filtered.ToList();
            var totalCount = list.Count;

            // Paginate
            if (options?.Page is >= 0 && options?.PerPage is > 0)
            {
                var skip = options.Page.Value * options.PerPage.Value;
                list = list.Skip(skip).Take(options.PerPage.Value).ToList();
            }

            return new SessionListResult
            {
                Sessions = list,
                HasMore = options?.Page is not null && options?.PerPage is not null &&
                          (options.Page.Value + 1) * options.PerPage.Value < totalCount,
                TotalCount = totalCount
            };
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var filePath = GetSessionFilePath(sessionId);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task SaveMessagesAsync(
        string sessionId,
        IEnumerable<SessionMessage> messages,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);
        ArgumentNullException.ThrowIfNull(messages);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var file = await ReadSessionFileAsync(sessionId, cancellationToken)
                ?? throw new InvalidOperationException($"Session '{sessionId}' not found.");

            file.Messages.AddRange(messages.Select(SessionMessageDto.FromSessionMessage));
            file.Info.MessageCount = file.Messages.Count;
            file.Info.UpdatedAt = DateTimeOffset.UtcNow;

            await WriteSessionFileAsync(file, cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<HistoryResult> GetMessagesAsync(
        string sessionId,
        HistoryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var file = await ReadSessionFileAsync(sessionId, cancellationToken);
            if (file is null)
            {
                return new HistoryResult
                {
                    Messages = [],
                    HasMore = false,
                    TotalCount = 0
                };
            }

            IEnumerable<SessionMessage> messages = file.Messages.Select(m => m.ToSessionMessage());

            // Filter by date range
            if (options?.StartDate is not null)
            {
                messages = messages.Where(m => m.Timestamp >= options.StartDate.Value);
            }
            if (options?.EndDate is not null)
            {
                messages = messages.Where(m => m.Timestamp <= options.EndDate.Value);
            }

            // Filter by role
            if (options?.Role is not null)
            {
                messages = messages.Where(m => m.Role == options.Role.Value);
            }

            var list = messages.ToList();
            var totalCount = list.Count;

            // Paginate
            if (options?.Page is >= 0 && options?.PerPage is > 0)
            {
                var skip = options.Page.Value * options.PerPage.Value;
                list = list.Skip(skip).Take(options.PerPage.Value).ToList();
            }

            return new HistoryResult
            {
                Messages = list,
                HasMore = options?.Page is not null && options?.PerPage is not null &&
                          (options.Page.Value + 1) * options.PerPage.Value < totalCount,
                TotalCount = totalCount
            };
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<SessionMessage?> GetMessageAsync(
        string sessionId,
        string messageId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);
        ArgumentNullException.ThrowIfNull(messageId);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var file = await ReadSessionFileAsync(sessionId, cancellationToken);
            var dto = file?.Messages.FirstOrDefault(m => m.MessageId == messageId);
            return dto?.ToSessionMessage();
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task UpdateSessionStatsAsync(
        string sessionId,
        int messageCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionId);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var file = await ReadSessionFileAsync(sessionId, cancellationToken);
            if (file is not null)
            {
                file.Info.MessageCount = messageCount;
                file.Info.UpdatedAt = DateTimeOffset.UtcNow;
                await WriteSessionFileAsync(file, cancellationToken);
            }
        }
        finally
        {
            _lock.Release();
        }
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
