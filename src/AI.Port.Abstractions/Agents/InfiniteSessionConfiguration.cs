namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Configuration for infinite sessions (automatic context management).
/// </summary>
public sealed class InfiniteSessionConfiguration
{
    /// <summary>
    /// Gets or sets whether infinite sessions are enabled.
    /// Default is true.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the threshold (0.0-1.0) at which background compaction starts.
    /// Default is 0.80 (80% context usage).
    /// </summary>
    public double BackgroundCompactionThreshold { get; set; } = 0.80;

    /// <summary>
    /// Gets or sets the threshold (0.0-1.0) at which requests block until compaction completes.
    /// Default is 0.95 (95% context usage).
    /// </summary>
    public double BufferExhaustionThreshold { get; set; } = 0.95;
}
