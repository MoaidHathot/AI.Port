namespace AI.Port.Abstractions.Sessions;

/// <summary>
/// Result of listing sessions.
/// </summary>
public sealed class SessionListResult
{
    /// <summary>
    /// Gets the sessions in this page.
    /// </summary>
    public required IReadOnlyList<SessionInfo> Sessions { get; init; }

    /// <summary>
    /// Gets whether more pages are available.
    /// </summary>
    public bool HasMore { get; init; }

    /// <summary>
    /// Gets the total count of sessions matching the filter (if available).
    /// </summary>
    public int? TotalCount { get; init; }
}
