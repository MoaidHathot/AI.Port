namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Configuration for session lifecycle hooks.
/// </summary>
public sealed class SessionHooksConfiguration
{
    /// <summary>
    /// Called before each tool execution. Can allow/deny or modify arguments.
    /// </summary>
    public Func<PreToolUseInput, Task<PreToolUseOutput>>? OnPreToolUse { get; set; }

    /// <summary>
    /// Called after each tool execution. Can modify results or add context.
    /// </summary>
    public Func<PostToolUseInput, Task<PostToolUseOutput>>? OnPostToolUse { get; set; }

    /// <summary>
    /// Called when user submits a prompt. Can modify the prompt before processing.
    /// </summary>
    public Func<UserPromptSubmittedInput, Task<UserPromptSubmittedOutput>>? OnUserPromptSubmitted { get; set; }

    /// <summary>
    /// Called when a session starts or resumes.
    /// </summary>
    public Func<SessionStartInput, Task<SessionStartOutput>>? OnSessionStart { get; set; }

    /// <summary>
    /// Called when session ends for cleanup or logging.
    /// </summary>
    public Func<SessionEndInput, Task>? OnSessionEnd { get; set; }

    /// <summary>
    /// Called when an error occurs with retry/skip/abort strategies.
    /// </summary>
    public Func<ErrorOccurredInput, Task<ErrorOccurredOutput>>? OnErrorOccurred { get; set; }
}

#region Hook Input/Output Types

/// <summary>
/// Input for the pre-tool-use hook.
/// </summary>
public sealed class PreToolUseInput
{
    /// <summary>
    /// Gets the name of the tool being invoked.
    /// </summary>
    public required string ToolName { get; init; }

    /// <summary>
    /// Gets the arguments passed to the tool.
    /// </summary>
    public required IDictionary<string, object?> ToolArgs { get; init; }
}

/// <summary>
/// Output for the pre-tool-use hook.
/// </summary>
public sealed class PreToolUseOutput
{
    /// <summary>
    /// Gets or sets the permission decision: "allow", "deny", or "ask".
    /// </summary>
    public required string PermissionDecision { get; set; }

    /// <summary>
    /// Gets or sets optionally modified tool arguments.
    /// </summary>
    public IDictionary<string, object?>? ModifiedArgs { get; set; }

    /// <summary>
    /// Gets or sets additional context for the model.
    /// </summary>
    public string? AdditionalContext { get; set; }
}

/// <summary>
/// Input for the post-tool-use hook.
/// </summary>
public sealed class PostToolUseInput
{
    /// <summary>
    /// Gets the name of the tool that was invoked.
    /// </summary>
    public required string ToolName { get; init; }

    /// <summary>
    /// Gets the result from the tool execution.
    /// </summary>
    public object? ToolResult { get; init; }
}

/// <summary>
/// Output for the post-tool-use hook.
/// </summary>
public sealed class PostToolUseOutput
{
    /// <summary>
    /// Gets or sets additional context for the model.
    /// </summary>
    public string? AdditionalContext { get; set; }
}

/// <summary>
/// Input for the user-prompt-submitted hook.
/// </summary>
public sealed class UserPromptSubmittedInput
{
    /// <summary>
    /// Gets the user's prompt.
    /// </summary>
    public required string Prompt { get; init; }
}

/// <summary>
/// Output for the user-prompt-submitted hook.
/// </summary>
public sealed class UserPromptSubmittedOutput
{
    /// <summary>
    /// Gets or sets the optionally modified prompt.
    /// </summary>
    public string? ModifiedPrompt { get; set; }
}

/// <summary>
/// Input for the session-start hook.
/// </summary>
public sealed class SessionStartInput
{
    /// <summary>
    /// Gets the source of the session start: "startup", "resume", or "new".
    /// </summary>
    public required string Source { get; init; }
}

/// <summary>
/// Output for the session-start hook.
/// </summary>
public sealed class SessionStartOutput
{
    /// <summary>
    /// Gets or sets additional context for the session.
    /// </summary>
    public string? AdditionalContext { get; set; }
}

/// <summary>
/// Input for the session-end hook.
/// </summary>
public sealed class SessionEndInput
{
    /// <summary>
    /// Gets the reason the session ended.
    /// </summary>
    public required string Reason { get; init; }
}

/// <summary>
/// Input for the error-occurred hook.
/// </summary>
public sealed class ErrorOccurredInput
{
    /// <summary>
    /// Gets the error that occurred.
    /// </summary>
    public required string Error { get; init; }

    /// <summary>
    /// Gets the context in which the error occurred.
    /// </summary>
    public required string ErrorContext { get; init; }
}

/// <summary>
/// Output for the error-occurred hook.
/// </summary>
public sealed class ErrorOccurredOutput
{
    /// <summary>
    /// Gets or sets the error handling strategy: "retry", "skip", or "abort".
    /// </summary>
    public required string ErrorHandling { get; set; }
}

#endregion
