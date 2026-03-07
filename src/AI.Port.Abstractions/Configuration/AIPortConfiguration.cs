using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Authentication;
using AI.Port.Abstractions.Tools;

namespace AI.Port.Abstractions.Configuration;

/// <summary>
/// Represents the complete configuration for AI.Port.
/// </summary>
public sealed class AIPortConfiguration
{
    /// <summary>
    /// Gets the authentication configuration.
    /// </summary>
    public AuthenticationConfiguration? Authentication { get; internal set; }

    /// <summary>
    /// Gets the configured agents.
    /// </summary>
    public IReadOnlyList<AgentConfiguration> Agents { get; internal set; } = [];

    /// <summary>
    /// Gets whether agents should be auto-invoked globally.
    /// Individual agent settings override this when specified.
    /// </summary>
    public bool GlobalAutoInvoke { get; internal set; }

    /// <summary>
    /// Gets the configured tools (AI functions and MCP servers).
    /// </summary>
    public IReadOnlyList<ToolConfiguration> Tools { get; internal set; } = [];

    /// <summary>
    /// Creates a new configuration builder.
    /// </summary>
    public static AIPortConfigurationBuilder CreateBuilder() => new();
}
