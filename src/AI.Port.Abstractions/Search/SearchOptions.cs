namespace AI.Port.Abstractions.Search;

/// <summary>
/// Options for searching messages.
/// </summary>
public sealed class SearchOptions
{
    /// <summary>
    /// Gets or sets the maximum number of results to return.
    /// </summary>
    public int? MaxResults { get; init; }

    /// <summary>
    /// Gets or sets a role filter to only search messages of a specific role.
    /// </summary>
    public SessionMessageRole? Role { get; init; }

    /// <summary>
    /// Gets or sets the start date filter (inclusive).
    /// </summary>
    public DateTimeOffset? StartDate { get; init; }

    /// <summary>
    /// Gets or sets the end date filter (inclusive).
    /// </summary>
    public DateTimeOffset? EndDate { get; init; }
}
