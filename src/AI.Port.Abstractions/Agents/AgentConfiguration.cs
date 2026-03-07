using AI.Port.Abstractions.Tools;

namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Configuration for an AI agent.
/// </summary>
public sealed class AgentConfiguration
{
    /// <summary>
    /// Gets or sets the unique name/identifier for this agent.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the model to use (e.g., "gpt-5", "claude-sonnet-4.5").
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    /// Gets or sets the reasoning effort level for models that support it.
    /// Valid values: "low", "medium", "high", "xhigh".
    /// </summary>
    public string? ReasoningEffort { get; set; }

    /// <summary>
    /// Gets or sets whether this agent can be auto-invoked.
    /// When true, the agent may be invoked automatically based on context.
    /// </summary>
    public bool CanAutoInvoke { get; set; }

    /// <summary>
    /// Gets or sets whether streaming is enabled for this agent.
    /// When true, response chunks are streamed as they're generated.
    /// </summary>
    public bool Streaming { get; set; }

    /// <summary>
    /// Gets or sets the system message configuration.
    /// </summary>
    public SystemMessageConfiguration? SystemMessage { get; set; }

    /// <summary>
    /// Gets or sets the list of tool names to allow.
    /// If null, all tools are available.
    /// </summary>
    public IReadOnlyList<string>? AvailableTools { get; set; }

    /// <summary>
    /// Gets or sets the list of tool names to exclude.
    /// </summary>
    public IReadOnlyList<string>? ExcludedTools { get; set; }

    /// <summary>
    /// Gets or sets the infinite sessions configuration.
    /// </summary>
    public InfiniteSessionConfiguration? InfiniteSessions { get; set; }

    /// <summary>
    /// Gets or sets the session hooks configuration.
    /// </summary>
    public SessionHooksConfiguration? Hooks { get; set; }

    /// <summary>
    /// Gets or sets the handler for user input requests from the agent.
    /// Enables the ask_user tool.
    /// </summary>
    public Func<UserInputRequest, Task<UserInputResponse>>? OnUserInputRequest { get; set; }

    /// <summary>
    /// Gets or sets custom sub-agents that can be invoked by the runtime.
    /// </summary>
    /// <remarks>
    /// Custom agents are lightweight agent definitions attached to a session. Each agent has its own
    /// system prompt, tool restrictions, and optional MCP servers. When a user's request matches an
    /// agent's expertise, the runtime automatically delegates to that agent as a sub-agent.
    /// </remarks>
    public IReadOnlyList<CustomAgentConfiguration>? CustomAgents { get; set; }

    /// <summary>
    /// Gets or sets MCP server configurations specific to this agent.
    /// </summary>
    public IReadOnlyDictionary<string, McpServerConfiguration>? McpServers { get; set; }
}
