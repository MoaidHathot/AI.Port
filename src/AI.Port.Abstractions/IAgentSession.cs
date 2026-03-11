using AI.Port.Abstractions.Search;
using AI.Port.Abstractions.Sessions;

namespace AI.Port.Abstractions;

/// <summary>
/// Represents an active session with an AI agent.
/// </summary>
public interface IAgentSession : IAsyncDisposable
{
    /// <summary>
    /// Gets the session ID.
    /// </summary>
    string SessionId { get; }

    /// <summary>
    /// Gets the agent name.
    /// </summary>
    string AgentName { get; }

    /// <summary>
    /// Gets the workspace path (when infinite sessions are enabled).
    /// </summary>
    string? WorkspacePath { get; }

    /// <summary>
    /// Gets the resource ID (user ID, org ID, etc.) that owns this session.
    /// </summary>
    string? ResourceId { get; }

    /// <summary>
    /// Gets the session title.
    /// </summary>
    string? Title { get; }

    /// <summary>
    /// Gets custom metadata associated with the session.
    /// </summary>
    IReadOnlyDictionary<string, object>? Metadata { get; }

    /// <summary>
    /// Gets when the session was created.
    /// </summary>
    DateTimeOffset CreatedAt { get; }

    /// <summary>
    /// Gets when the session was last updated.
    /// </summary>
    DateTimeOffset UpdatedAt { get; }

    /// <summary>
    /// Sets the session title.
    /// </summary>
    /// <param name="title">The new title.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SetTitleAsync(string title, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a metadata value.
    /// </summary>
    /// <param name="key">The metadata key.</param>
    /// <param name="value">The metadata value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpdateMetadataAsync(string key, object value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a message to the agent.
    /// </summary>
    /// <param name="prompt">The prompt to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The agent's response.</returns>
    Task<AgentResponse> SendAsync(string prompt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a message with options to the agent.
    /// </summary>
    /// <param name="options">The invocation options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The agent's response.</returns>
    Task<AgentResponse> SendAsync(AgentInvocationOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a message with streaming response.
    /// </summary>
    /// <param name="prompt">The prompt to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An async enumerable of response chunks.</returns>
    IAsyncEnumerable<AgentResponseChunk> SendStreamingAsync(string prompt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a message with streaming response and options.
    /// </summary>
    /// <param name="options">The invocation options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An async enumerable of response chunks.</returns>
    IAsyncEnumerable<AgentResponseChunk> SendStreamingAsync(AgentInvocationOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Aborts the currently processing message.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task AbortAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all messages/events from this session.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The session history.</returns>
    Task<IReadOnlyList<SessionMessage>> GetHistoryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets messages from this session with filtering and pagination.
    /// </summary>
    /// <param name="options">Optional history options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The history result with messages and pagination info.</returns>
    Task<HistoryResult> GetHistoryAsync(HistoryOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific message by ID.
    /// </summary>
    /// <param name="messageId">The message ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The message, or null if not found.</returns>
    Task<SessionMessage?> GetMessageAsync(string messageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches messages within this session.
    /// </summary>
    /// <param name="query">The search query.</param>
    /// <param name="options">Optional search options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Messages matching the search query.</returns>
    Task<IReadOnlyList<SessionMessage>> SearchAsync(
        string query,
        SearchOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Subscribes to session events.
    /// </summary>
    /// <param name="handler">The event handler.</param>
    /// <returns>A disposable to unsubscribe.</returns>
    IDisposable Subscribe(Action<SessionEvent> handler);
}

/// <summary>
/// Represents a message in the session history.
/// </summary>
public sealed class SessionMessage
{
    /// <summary>
    /// Gets the unique message identifier.
    /// </summary>
    public required string MessageId { get; init; }

    /// <summary>
    /// Gets the message role.
    /// </summary>
    public required SessionMessageRole Role { get; init; }

    /// <summary>
    /// Gets the message content.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Gets the timestamp.
    /// </summary>
    public DateTimeOffset Timestamp { get; init; }
}

/// <summary>
/// Specifies the role of a session message.
/// </summary>
public enum SessionMessageRole
{
    /// <summary>
    /// User message.
    /// </summary>
    User,

    /// <summary>
    /// Assistant message.
    /// </summary>
    Assistant,

    /// <summary>
    /// System message.
    /// </summary>
    System,

    /// <summary>
    /// Tool result.
    /// </summary>
    Tool
}

/// <summary>
/// Represents a session event.
/// </summary>
public abstract class SessionEvent
{
    /// <summary>
    /// Gets the event type.
    /// </summary>
    public abstract string Type { get; }

    /// <summary>
    /// Gets the timestamp.
    /// </summary>
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Event when the assistant sends a message.
/// </summary>
public sealed class AssistantMessageEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "assistant_message";

    /// <summary>
    /// Gets the message content.
    /// </summary>
    public required string Content { get; init; }
}

/// <summary>
/// Event for streaming message delta.
/// </summary>
public sealed class AssistantMessageDeltaEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "assistant_message_delta";

    /// <summary>
    /// Gets the delta content.
    /// </summary>
    public required string DeltaContent { get; init; }
}

/// <summary>
/// Event when reasoning content is available.
/// </summary>
public sealed class AssistantReasoningEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "assistant_reasoning";

    /// <summary>
    /// Gets the reasoning content.
    /// </summary>
    public required string Content { get; init; }
}

/// <summary>
/// Event for streaming reasoning delta.
/// </summary>
public sealed class AssistantReasoningDeltaEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "assistant_reasoning_delta";

    /// <summary>
    /// Gets the delta content.
    /// </summary>
    public required string DeltaContent { get; init; }
}

/// <summary>
/// Event when a tool execution starts.
/// </summary>
public sealed class ToolExecutionStartEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "tool_execution_start";

    /// <summary>
    /// Gets the unique execution ID for this tool invocation.
    /// Use this to correlate with <see cref="ToolExecutionCompleteEvent"/>.
    /// </summary>
    public required string ExecutionId { get; init; }

    /// <summary>
    /// Gets the tool name.
    /// </summary>
    public required string ToolName { get; init; }

    /// <summary>
    /// Gets the tool arguments.
    /// </summary>
    public object? Arguments { get; init; }

    /// <summary>
    /// Gets the MCP server name if this is an MCP tool.
    /// </summary>
    public string? McpServerName { get; init; }

    /// <summary>
    /// Gets the MCP tool name if this is an MCP tool.
    /// </summary>
    public string? McpToolName { get; init; }

    /// <summary>
    /// Gets the parent tool call ID if this is a nested tool call.
    /// </summary>
    public string? ParentExecutionId { get; init; }
}

/// <summary>
/// Event when a tool execution completes.
/// </summary>
public sealed class ToolExecutionCompleteEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "tool_execution_complete";

    /// <summary>
    /// Gets the unique execution ID for this tool invocation.
    /// Correlates with <see cref="ToolExecutionStartEvent.ExecutionId"/>.
    /// </summary>
    public required string ExecutionId { get; init; }

    /// <summary>
    /// Gets the tool name.
    /// </summary>
    public required string ToolName { get; init; }

    /// <summary>
    /// Gets whether the tool execution was successful.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the tool result.
    /// </summary>
    public object? Result { get; init; }

    /// <summary>
    /// Gets the error information if the tool execution failed.
    /// </summary>
    public object? Error { get; init; }

    /// <summary>
    /// Gets the parent tool call ID if this is a nested tool call.
    /// </summary>
    public string? ParentExecutionId { get; init; }
}

/// <summary>
/// Event when the session becomes idle.
/// </summary>
public sealed class SessionIdleEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "session_idle";
}

/// <summary>
/// Event when a session error occurs.
/// </summary>
public sealed class SessionErrorEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "session_error";

    /// <summary>
    /// Gets the error message.
    /// </summary>
    public required string Message { get; init; }
}

/// <summary>
/// Event when session compaction starts.
/// </summary>
public sealed class SessionCompactionStartEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "session_compaction_start";
}

/// <summary>
/// Event when session compaction completes.
/// </summary>
public sealed class SessionCompactionCompleteEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "session_compaction_complete";

    /// <summary>
    /// Gets the token count before compaction.
    /// </summary>
    public int TokensBefore { get; init; }

    /// <summary>
    /// Gets the token count after compaction.
    /// </summary>
    public int TokensAfter { get; init; }
}

/// <summary>
/// Event when a user message is added.
/// </summary>
public sealed class UserMessageEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "user_message";

    /// <summary>
    /// Gets the message content.
    /// </summary>
    public required string Content { get; init; }
}

/// <summary>
/// Event when a session starts.
/// </summary>
public sealed class SessionStartEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "session_start";

    /// <summary>
    /// Gets the source of the session start (startup, resume, new).
    /// </summary>
    public string? Source { get; init; }
}

/// <summary>
/// Event when a sub-agent is selected by the runtime.
/// </summary>
public sealed class SubagentSelectedEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "subagent_selected";

    /// <summary>
    /// Gets the unique identifier of the selected agent.
    /// </summary>
    public required string AgentName { get; init; }

    /// <summary>
    /// Gets the human-readable display name of the agent.
    /// </summary>
    public string? AgentDisplayName { get; init; }

    /// <summary>
    /// Gets the tools available to the selected agent.
    /// </summary>
    public IReadOnlyList<string>? Tools { get; init; }
}

/// <summary>
/// Event when a sub-agent begins execution.
/// </summary>
public sealed class SubagentStartedEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "subagent_started";

    /// <summary>
    /// Gets the tool call ID for correlation.
    /// </summary>
    public required string ToolCallId { get; init; }

    /// <summary>
    /// Gets the unique identifier of the agent.
    /// </summary>
    public required string AgentName { get; init; }

    /// <summary>
    /// Gets the human-readable display name of the agent.
    /// </summary>
    public string? AgentDisplayName { get; init; }

    /// <summary>
    /// Gets the description of the agent.
    /// </summary>
    public string? AgentDescription { get; init; }
}

/// <summary>
/// Event when a sub-agent completes successfully.
/// </summary>
public sealed class SubagentCompletedEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "subagent_completed";

    /// <summary>
    /// Gets the tool call ID for correlation.
    /// </summary>
    public required string ToolCallId { get; init; }

    /// <summary>
    /// Gets the unique identifier of the agent.
    /// </summary>
    public required string AgentName { get; init; }

    /// <summary>
    /// Gets the human-readable display name of the agent.
    /// </summary>
    public string? AgentDisplayName { get; init; }
}

/// <summary>
/// Event when a sub-agent encounters an error.
/// </summary>
public sealed class SubagentFailedEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "subagent_failed";

    /// <summary>
    /// Gets the tool call ID for correlation.
    /// </summary>
    public required string ToolCallId { get; init; }

    /// <summary>
    /// Gets the unique identifier of the agent.
    /// </summary>
    public required string AgentName { get; init; }

    /// <summary>
    /// Gets the human-readable display name of the agent.
    /// </summary>
    public string? AgentDisplayName { get; init; }

    /// <summary>
    /// Gets the error message.
    /// </summary>
    public string? Error { get; init; }
}

/// <summary>
/// Event when the runtime switches away from a sub-agent.
/// </summary>
public sealed class SubagentDeselectedEvent : SessionEvent
{
    /// <inheritdoc />
    public override string Type => "subagent_deselected";
}
