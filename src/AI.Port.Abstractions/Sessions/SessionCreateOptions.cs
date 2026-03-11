namespace AI.Port.Abstractions.Sessions;

/// <summary>
/// Options for creating a new session.
/// </summary>
public sealed class SessionCreateOptions
{
    /// <summary>
    /// Gets or sets the resource ID (user ID, org ID, etc.) that owns this session.
    /// </summary>
    public string? ResourceId { get; init; }

    /// <summary>
    /// Gets or sets the session title.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets or sets custom metadata for the session.
    /// </summary>
    public IDictionary<string, object>? Metadata { get; init; }
}
