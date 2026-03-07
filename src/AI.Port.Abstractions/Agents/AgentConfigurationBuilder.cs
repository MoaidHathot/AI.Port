namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Fluent builder for creating <see cref="AgentConfiguration"/>.
/// </summary>
public sealed class AgentConfigurationBuilder
{
    private readonly AgentConfiguration _configuration;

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
    /// Builds the agent configuration.
    /// </summary>
    public AgentConfiguration Build() => _configuration;
}
