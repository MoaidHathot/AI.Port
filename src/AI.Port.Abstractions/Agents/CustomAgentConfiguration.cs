using AI.Port.Abstractions.Tools;

namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Configuration for a custom sub-agent that can be invoked by the runtime.
/// </summary>
/// <remarks>
/// Custom agents are lightweight agent definitions attached to a session. Each agent has its own
/// system prompt, tool restrictions, and optional MCP servers. When a user's request matches an
/// agent's expertise, the runtime automatically delegates to that agent as a sub-agent.
/// </remarks>
public sealed class CustomAgentConfiguration
{
    /// <summary>
    /// Gets or sets the unique identifier for the agent.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the human-readable display name shown in events.
    /// </summary>
    public string? DisplayName { get; set; }

    /// <summary>
    /// Gets or sets what the agent does. This helps the runtime select the appropriate agent.
    /// </summary>
    /// <remarks>
    /// A good description helps the runtime match user intent to the right agent.
    /// Be specific about the agent's expertise and capabilities.
    /// </remarks>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the system prompt for the agent.
    /// </summary>
    public required string Prompt { get; set; }

    /// <summary>
    /// Gets or sets the tool names the agent can use.
    /// If null, all tools are available.
    /// </summary>
    public IReadOnlyList<string>? Tools { get; set; }

    /// <summary>
    /// Gets or sets the MCP server configurations specific to this agent.
    /// </summary>
    public IReadOnlyDictionary<string, McpServerConfiguration>? McpServers { get; set; }

    /// <summary>
    /// Gets or sets whether the runtime can auto-select this agent based on user intent.
    /// Default is true.
    /// </summary>
    /// <remarks>
    /// Set to false to prevent the runtime from auto-selecting an agent.
    /// Useful for agents you only want invoked through explicit user requests.
    /// </remarks>
    public bool Infer { get; set; } = true;
}
