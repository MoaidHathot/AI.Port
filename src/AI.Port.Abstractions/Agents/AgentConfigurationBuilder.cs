using AI.Port.Abstractions.Tools;

namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Fluent builder for creating <see cref="AgentConfiguration"/>.
/// </summary>
public sealed class AgentConfigurationBuilder
{
    private readonly AgentConfiguration _configuration;
    private readonly List<CustomAgentConfiguration> _customAgents = [];
    private readonly Dictionary<string, McpServerConfiguration> _mcpServers = [];

    /// <summary>
    /// Creates a new agent configuration builder.
    /// </summary>
    /// <param name="name">The agent name.</param>
    public AgentConfigurationBuilder(string name)
    {
        _configuration = new AgentConfiguration { Name = name };
    }

    /// <summary>
    /// Sets the model to use.
    /// </summary>
    /// <param name="model">The model identifier (e.g., "gpt-5", "claude-sonnet-4.5").</param>
    public AgentConfigurationBuilder WithModel(string model)
    {
        _configuration.Model = model;
        return this;
    }

    /// <summary>
    /// Sets the reasoning effort level.
    /// </summary>
    /// <param name="effort">The reasoning effort: "low", "medium", "high", or "xhigh".</param>
    public AgentConfigurationBuilder WithReasoningEffort(string effort)
    {
        _configuration.ReasoningEffort = effort;
        return this;
    }

    /// <summary>
    /// Sets whether this agent can be auto-invoked.
    /// </summary>
    /// <param name="canAutoInvoke">True to allow auto-invocation.</param>
    public AgentConfigurationBuilder WithAutoInvoke(bool canAutoInvoke = true)
    {
        _configuration.CanAutoInvoke = canAutoInvoke;
        return this;
    }

    /// <summary>
    /// Enables streaming for this agent.
    /// </summary>
    /// <param name="enabled">True to enable streaming.</param>
    public AgentConfigurationBuilder WithStreaming(bool enabled = true)
    {
        _configuration.Streaming = enabled;
        return this;
    }

    /// <summary>
    /// Sets the system message (append mode).
    /// </summary>
    /// <param name="content">The system message content to append.</param>
    public AgentConfigurationBuilder WithSystemMessage(string content)
    {
        _configuration.SystemMessage = new SystemMessageConfiguration
        {
            Mode = SystemMessageMode.Append,
            Content = content
        };
        return this;
    }

    /// <summary>
    /// Sets the system message with a specific mode.
    /// </summary>
    /// <param name="content">The system message content.</param>
    /// <param name="mode">The system message mode.</param>
    public AgentConfigurationBuilder WithSystemMessage(string content, SystemMessageMode mode)
    {
        _configuration.SystemMessage = new SystemMessageConfiguration
        {
            Mode = mode,
            Content = content
        };
        return this;
    }

    /// <summary>
    /// Replaces the entire system message (removes guardrails).
    /// </summary>
    /// <param name="content">The system message content.</param>
    public AgentConfigurationBuilder WithReplacedSystemMessage(string content)
    {
        _configuration.SystemMessage = new SystemMessageConfiguration
        {
            Mode = SystemMessageMode.Replace,
            Content = content
        };
        return this;
    }

    /// <summary>
    /// Sets the available tools for this agent.
    /// </summary>
    /// <param name="toolNames">The tool names to allow.</param>
    public AgentConfigurationBuilder WithAvailableTools(params string[] toolNames)
    {
        _configuration.AvailableTools = toolNames;
        return this;
    }

    /// <summary>
    /// Sets the excluded tools for this agent.
    /// </summary>
    /// <param name="toolNames">The tool names to exclude.</param>
    public AgentConfigurationBuilder WithExcludedTools(params string[] toolNames)
    {
        _configuration.ExcludedTools = toolNames;
        return this;
    }

    /// <summary>
    /// Configures infinite sessions.
    /// </summary>
    /// <param name="enabled">Whether infinite sessions are enabled.</param>
    /// <param name="backgroundThreshold">Background compaction threshold (0.0-1.0).</param>
    /// <param name="exhaustionThreshold">Buffer exhaustion threshold (0.0-1.0).</param>
    public AgentConfigurationBuilder WithInfiniteSessions(
        bool enabled = true,
        double backgroundThreshold = 0.80,
        double exhaustionThreshold = 0.95)
    {
        _configuration.InfiniteSessions = new InfiniteSessionConfiguration
        {
            Enabled = enabled,
            BackgroundCompactionThreshold = backgroundThreshold,
            BufferExhaustionThreshold = exhaustionThreshold
        };
        return this;
    }

    /// <summary>
    /// Disables infinite sessions.
    /// </summary>
    public AgentConfigurationBuilder WithoutInfiniteSessions()
    {
        _configuration.InfiniteSessions = new InfiniteSessionConfiguration { Enabled = false };
        return this;
    }

    /// <summary>
    /// Configures session hooks.
    /// </summary>
    /// <param name="configure">The configuration action.</param>
    public AgentConfigurationBuilder WithHooks(Action<SessionHooksConfiguration> configure)
    {
        _configuration.Hooks ??= new SessionHooksConfiguration();
        configure(_configuration.Hooks);
        return this;
    }

    /// <summary>
    /// Sets the user input request handler (enables ask_user tool).
    /// </summary>
    /// <param name="handler">The handler function.</param>
    public AgentConfigurationBuilder WithUserInputHandler(Func<UserInputRequest, Task<UserInputResponse>> handler)
    {
        _configuration.OnUserInputRequest = handler;
        return this;
    }

    /// <summary>
    /// Adds a custom sub-agent that can be invoked by the runtime.
    /// </summary>
    /// <param name="name">The unique agent identifier.</param>
    /// <param name="prompt">The system prompt for the agent.</param>
    /// <param name="configure">Optional configuration action.</param>
    public AgentConfigurationBuilder WithCustomAgent(string name, string prompt, Action<CustomAgentConfigurationBuilder>? configure = null)
    {
        var builder = new CustomAgentConfigurationBuilder(name, prompt);
        configure?.Invoke(builder);
        _customAgents.Add(builder.Build());
        return this;
    }

    /// <summary>
    /// Adds a custom sub-agent configuration.
    /// </summary>
    /// <param name="configuration">The custom agent configuration.</param>
    public AgentConfigurationBuilder WithCustomAgent(CustomAgentConfiguration configuration)
    {
        _customAgents.Add(configuration);
        return this;
    }

    /// <summary>
    /// Adds an MCP server specific to this agent.
    /// </summary>
    /// <param name="name">The server name.</param>
    /// <param name="command">The command to execute.</param>
    /// <param name="arguments">Optional command arguments.</param>
    public AgentConfigurationBuilder WithMcpServer(string name, string command, params string[] arguments)
    {
        _mcpServers[name] = McpServerConfiguration.Create(name, command, arguments);
        return this;
    }

    /// <summary>
    /// Adds an MCP server specific to this agent.
    /// </summary>
    /// <param name="configuration">The MCP server configuration.</param>
    public AgentConfigurationBuilder WithMcpServer(McpServerConfiguration configuration)
    {
        _mcpServers[configuration.Name] = configuration;
        return this;
    }

    /// <summary>
    /// Adds an MCP server using a configuration action.
    /// </summary>
    /// <param name="name">The server name.</param>
    /// <param name="command">The command to execute.</param>
    /// <param name="configure">The configuration action.</param>
    public AgentConfigurationBuilder WithMcpServer(string name, string command, Action<McpServerConfigurationBuilder> configure)
    {
        var builder = new McpServerConfigurationBuilder(name, command);
        configure(builder);
        _mcpServers[name] = builder.Build();
        return this;
    }

    /// <summary>
    /// Builds the agent configuration.
    /// </summary>
    public AgentConfiguration Build()
    {
        if (_customAgents.Count > 0)
        {
            _configuration.CustomAgents = _customAgents;
        }

        if (_mcpServers.Count > 0)
        {
            _configuration.McpServers = _mcpServers;
        }

        return _configuration;
    }
}
