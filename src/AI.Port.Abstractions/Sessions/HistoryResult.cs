namespace AI.Port.Abstractions.Sessions;

/// <summary>
/// Result of retrieving session history.
/// </summary>
public sealed class HistoryResult
{
    /// <summary>
    /// Gets the messages in this page.
    /// </summary>
    public required IReadOnlyList<SessionMessage> Messages { get; init; }

    /// <summary>
    /// Gets whether more pages are available.
    /// </summary>
    public bool HasMore { get; init; }

    /// <summary>
    /// Gets the total count of messages matching the filter (if available).
    /// </summary>
    public int? TotalCount { get; init; }
}
