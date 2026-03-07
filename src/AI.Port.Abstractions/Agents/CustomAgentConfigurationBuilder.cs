using AI.Port.Abstractions.Tools;

namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Fluent builder for creating <see cref="CustomAgentConfiguration"/>.
/// </summary>
public sealed class CustomAgentConfigurationBuilder
{
    private readonly CustomAgentConfiguration _configuration;
    private readonly Dictionary<string, McpServerConfiguration> _mcpServers = [];

    /// <summary>
    /// Creates a new custom agent configuration builder.
    /// </summary>
    /// <param name="name">The unique agent identifier.</param>
    /// <param name="prompt">The system prompt for the agent.</param>
    public CustomAgentConfigurationBuilder(string name, string prompt)
    {
        _configuration = new CustomAgentConfiguration
        {
            Name = name,
            Prompt = prompt
        };
    }

    /// <summary>
    /// Sets the human-readable display name.
    /// </summary>
    /// <param name="displayName">The display name shown in events.</param>
    public CustomAgentConfigurationBuilder WithDisplayName(string displayName)
    {
        _configuration.DisplayName = displayName;
        return this;
    }

    /// <summary>
    /// Sets the description of what the agent does.
    /// </summary>
    /// <param name="description">A specific description to help the runtime select the appropriate agent.</param>
    public CustomAgentConfigurationBuilder WithDescription(string description)
    {
        _configuration.Description = description;
        return this;
    }

    /// <summary>
    /// Sets the tool names the agent can use.
    /// </summary>
    /// <param name="toolNames">The tool names to allow. Pass null for all tools.</param>
    public CustomAgentConfigurationBuilder WithTools(params string[]? toolNames)
    {
        _configuration.Tools = toolNames;
        return this;
    }

    /// <summary>
    /// Adds an MCP server specific to this agent.
    /// </summary>
    /// <param name="name">The server name.</param>
    /// <param name="command">The command to execute.</param>
    /// <param name="arguments">Optional command arguments.</param>
    public CustomAgentConfigurationBuilder WithMcpServer(string name, string command, params string[] arguments)
    {
        _mcpServers[name] = McpServerConfiguration.Create(name, command, arguments);
        return this;
    }

    /// <summary>
    /// Adds an MCP server specific to this agent.
    /// </summary>
    /// <param name="configuration">The MCP server configuration.</param>
    public CustomAgentConfigurationBuilder WithMcpServer(McpServerConfiguration configuration)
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
    public CustomAgentConfigurationBuilder WithMcpServer(string name, string command, Action<McpServerConfigurationBuilder> configure)
    {
        var builder = new McpServerConfigurationBuilder(name, command);
        configure(builder);
        _mcpServers[name] = builder.Build();
        return this;
    }

    /// <summary>
    /// Sets whether the runtime can auto-select this agent.
    /// </summary>
    /// <param name="infer">True to allow inference, false to require explicit invocation.</param>
    public CustomAgentConfigurationBuilder WithInfer(bool infer)
    {
        _configuration.Infer = infer;
        return this;
    }

    /// <summary>
    /// Disables automatic agent selection by the runtime.
    /// The agent will only be invoked when explicitly requested.
    /// </summary>
    public CustomAgentConfigurationBuilder WithoutInfer()
    {
        _configuration.Infer = false;
        return this;
    }

    /// <summary>
    /// Builds the custom agent configuration.
    /// </summary>
    public CustomAgentConfiguration Build()
    {
        if (_mcpServers.Count > 0)
        {
            _configuration.McpServers = _mcpServers;
        }

        return _configuration;
    }
}
