namespace AI.Port.Abstractions.Sessions;

/// <summary>
/// Options for listing sessions.
/// </summary>
public sealed class SessionListOptions
{
    /// <summary>
    /// Gets or sets the resource ID to filter by (user ID, org ID, etc.).
    /// </summary>
    public string? ResourceId { get; init; }

    /// <summary>
    /// Gets or sets the page number (0-indexed).
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// Gets or sets the number of results per page.
    /// </summary>
    public int? PerPage { get; init; }

    /// <summary>
    /// Gets or sets metadata key-value pairs to filter by.
    /// </summary>
    public IReadOnlyDictionary<string, object>? MetadataFilter { get; init; }

    /// <summary>
    /// Gets or sets the sort order. Defaults to <see cref="SessionSortOrder.UpdatedDescending"/>.
    /// </summary>
    public SessionSortOrder SortOrder { get; init; } = SessionSortOrder.UpdatedDescending;
}

/// <summary>
/// Specifies the sort order for session listings.
/// </summary>
public enum SessionSortOrder
{
    /// <summary>
    /// Sort by creation date, oldest first.
    /// </summary>
    CreatedAscending,

    /// <summary>
    /// Sort by creation date, newest first.
    /// </summary>
    CreatedDescending,

    /// <summary>
    /// Sort by last update, oldest first.
    /// </summary>
    UpdatedAscending,

    /// <summary>
    /// Sort by last update, newest first.
    /// </summary>
    UpdatedDescending
}
