using AI.Port.Abstractions.Agents;

namespace AI.Port.Abstractions;

/// <summary>
/// Represents an AI Port instance for invoking AI agents.
/// </summary>
public interface IAIPort : IAsyncDisposable
{
    /// <summary>
    /// Gets the available agents.
    /// </summary>
    IReadOnlyList<string> Agents { get; }

    /// <summary>
    /// Invokes an agent with the specified prompt.
    /// </summary>
    /// <param name="agentName">The name of the agent to invoke.</param>
    /// <param name="prompt">The prompt to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The agent's response.</returns>
    Task<AgentResponse> InvokeAsync(string agentName, string prompt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Invokes an agent with the specified options.
    /// </summary>
    /// <param name="agentName">The name of the agent to invoke.</param>
    /// <param name="options">The invocation options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The agent's response.</returns>
    Task<AgentResponse> InvokeAsync(string agentName, AgentInvocationOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Invokes an agent with streaming response.
    /// </summary>
    /// <param name="agentName">The name of the agent to invoke.</param>
    /// <param name="prompt">The prompt to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An async enumerable of response chunks.</returns>
    IAsyncEnumerable<AgentResponseChunk> InvokeStreamingAsync(string agentName, string prompt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Invokes an agent with streaming response and options.
    /// </summary>
    /// <param name="agentName">The name of the agent to invoke.</param>
    /// <param name="options">The invocation options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An async enumerable of response chunks.</returns>
    IAsyncEnumerable<AgentResponseChunk> InvokeStreamingAsync(string agentName, AgentInvocationOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets or creates a session for the specified agent.
    /// </summary>
    /// <param name="agentName">The name of the agent.</param>
    /// <param name="sessionId">Optional session ID for resuming an existing session.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The agent session.</returns>
    Task<IAgentSession> GetSessionAsync(string agentName, string? sessionId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Options for invoking an agent.
/// </summary>
public sealed class AgentInvocationOptions
{
    /// <summary>
    /// Gets or sets the prompt to send.
    /// </summary>
    public required string Prompt { get; set; }

    /// <summary>
    /// Gets or sets file attachments.
    /// </summary>
    public IReadOnlyList<FileAttachment>? Attachments { get; set; }

    /// <summary>
    /// Gets or sets the session ID for continuing a conversation.
    /// </summary>
    public string? SessionId { get; set; }
}

/// <summary>
/// Represents a file attachment.
/// </summary>
public sealed class FileAttachment
{
    /// <summary>
    /// Gets or sets the file path.
    /// </summary>
    public required string Path { get; set; }

    /// <summary>
    /// Gets or sets an optional display name.
    /// </summary>
    public string? DisplayName { get; set; }
}

/// <summary>
/// Represents an agent's response.
/// </summary>
public sealed class AgentResponse
{
    /// <summary>
    /// Gets the response content.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Gets the session ID for this conversation.
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// Gets any reasoning content (if model supports it).
    /// </summary>
    public string? Reasoning { get; init; }
}

/// <summary>
/// Represents a streaming response chunk.
/// </summary>
public sealed class AgentResponseChunk
{
    /// <summary>
    /// Gets the chunk type.
    /// </summary>
    public required AgentResponseChunkType Type { get; init; }

    /// <summary>
    /// Gets the content of this chunk.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Gets the session ID.
    /// </summary>
    public string? SessionId { get; init; }

    /// <summary>
    /// Gets the execution ID for tool-related chunks (ToolStart, ToolComplete).
    /// Use this to correlate tool start and complete events.
    /// </summary>
    public string? ExecutionId { get; init; }

    /// <summary>
    /// Gets the agent name for sub-agent related chunks.
    /// </summary>
    public string? AgentName { get; init; }

    /// <summary>
    /// Gets the human-readable display name for sub-agent related chunks.
    /// </summary>
    public string? AgentDisplayName { get; init; }

    /// <summary>
    /// Gets the description for sub-agent related chunks (SubagentStarted).
    /// </summary>
    public string? AgentDescription { get; init; }

    /// <summary>
    /// Gets the tool call ID for sub-agent related chunks (SubagentStarted, SubagentCompleted, SubagentFailed).
    /// </summary>
    public string? ToolCallId { get; init; }

    /// <summary>
    /// Gets the tools available to the sub-agent (SubagentSelected).
    /// </summary>
    public IReadOnlyList<string>? Tools { get; init; }

    /// <summary>
    /// Gets the error message for failure chunks (Error, SubagentFailed).
    /// </summary>
    public string? Error { get; init; }
}

/// <summary>
/// Specifies the type of response chunk.
/// </summary>
public enum AgentResponseChunkType
{
    /// <summary>
    /// Content chunk from the assistant's response.
    /// </summary>
    Content,

    /// <summary>
    /// Reasoning chunk (chain of thought).
    /// </summary>
    Reasoning,

    /// <summary>
    /// Tool execution started.
    /// </summary>
    ToolStart,

    /// <summary>
    /// Tool execution completed.
    /// </summary>
    ToolComplete,

    /// <summary>
    /// Session is idle (processing complete).
    /// </summary>
    Idle,

    /// <summary>
    /// An error occurred.
    /// </summary>
    Error,

    /// <summary>
    /// A sub-agent has been selected by the runtime.
    /// </summary>
    SubagentSelected,

    /// <summary>
    /// A sub-agent has started execution.
    /// </summary>
    SubagentStarted,

    /// <summary>
    /// A sub-agent has completed successfully.
    /// </summary>
    SubagentCompleted,

    /// <summary>
    /// A sub-agent has failed.
    /// </summary>
    SubagentFailed,

    /// <summary>
    /// The runtime has switched away from a sub-agent.
    /// </summary>
    SubagentDeselected
}
