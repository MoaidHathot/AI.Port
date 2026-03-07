namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Configuration for system message customization.
/// </summary>
public sealed class SystemMessageConfiguration
{
    /// <summary>
    /// Gets or sets the mode for system message customization.
    /// </summary>
    public SystemMessageMode Mode { get; set; } = SystemMessageMode.Append;

    /// <summary>
    /// Gets or sets the system message content.
    /// </summary>
    public required string Content { get; set; }
}

/// <summary>
/// Specifies how the system message should be applied.
/// </summary>
public enum SystemMessageMode
{
    /// <summary>
    /// Append the content to the existing system message.
    /// </summary>
    Append,

    /// <summary>
    /// Replace the entire system message (removes all guardrails).
    /// </summary>
    Replace
}
