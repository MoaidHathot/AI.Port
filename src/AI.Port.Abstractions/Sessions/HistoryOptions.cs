namespace AI.Port.Abstractions.Sessions;

/// <summary>
/// Options for retrieving session history.
/// </summary>
public sealed class HistoryOptions
{
    /// <summary>
    /// Gets or sets the page number (0-indexed).
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// Gets or sets the number of results per page.
    /// </summary>
    public int? PerPage { get; init; }

    /// <summary>
    /// Gets or sets the start date filter (inclusive).
    /// </summary>
    public DateTimeOffset? StartDate { get; init; }

    /// <summary>
    /// Gets or sets the end date filter (inclusive).
    /// </summary>
    public DateTimeOffset? EndDate { get; init; }

    /// <summary>
    /// Gets or sets a role filter to only include messages of a specific role.
    /// </summary>
    public SessionMessageRole? Role { get; init; }
}
