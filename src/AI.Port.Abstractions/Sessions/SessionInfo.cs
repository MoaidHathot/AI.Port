namespace AI.Port.Abstractions.Sessions;

/// <summary>
/// Represents metadata about a session without loading its full history.
/// </summary>
public sealed record SessionInfo
{
    /// <summary>
    /// Gets the unique session identifier.
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// Gets the name of the agent this session belongs to.
    /// </summary>
    public required string AgentName { get; init; }

    /// <summary>
    /// Gets the resource identifier (user ID, org ID, etc.) that owns this session.
    /// </summary>
    public string? ResourceId { get; init; }

    /// <summary>
    /// Gets the session title.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets custom metadata associated with the session.
    /// </summary>
    public IReadOnlyDictionary<string, object>? Metadata { get; init; }

    /// <summary>
    /// Gets when the session was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Gets when the session was last updated.
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// Gets the number of messages in this session.
    /// </summary>
    public int MessageCount { get; init; }
}
