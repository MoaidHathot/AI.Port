using System.Collections.Concurrent;

namespace AI.Port.Github.SDK;

/// <summary>
/// Tracks tool executions to correlate start and complete events.
/// The SDK's ToolExecutionCompleteEvent doesn't include the tool name,
/// so we need to track it from the start event using the ToolCallId.
/// </summary>
internal sealed class ToolExecutionTracker
{
    private readonly ConcurrentDictionary<string, ToolExecutionInfo> _executions = new();

    /// <summary>
    /// Records a tool execution start event.
    /// </summary>
    /// <param name="toolCallId">The unique tool call ID.</param>
    /// <param name="toolName">The tool name.</param>
    /// <param name="arguments">The tool arguments.</param>
    /// <param name="mcpServerName">The MCP server name if applicable.</param>
    /// <param name="mcpToolName">The MCP tool name if applicable.</param>
    /// <param name="parentToolCallId">The parent tool call ID for nested calls.</param>
    public void RecordStart(
        string toolCallId,
        string toolName,
        object? arguments = null,
        string? mcpServerName = null,
        string? mcpToolName = null,
        string? parentToolCallId = null)
    {
        _executions[toolCallId] = new ToolExecutionInfo
        {
            ToolCallId = toolCallId,
            ToolName = toolName,
            Arguments = arguments,
            McpServerName = mcpServerName,
            McpToolName = mcpToolName,
            ParentToolCallId = parentToolCallId,
            StartTime = DateTimeOffset.UtcNow
        };
    }

    /// <summary>
    /// Gets the tool execution info for a completed tool call.
    /// </summary>
    /// <param name="toolCallId">The tool call ID.</param>
    /// <returns>The execution info, or null if not found.</returns>
    public ToolExecutionInfo? GetExecutionInfo(string toolCallId)
    {
        _executions.TryGetValue(toolCallId, out var info);
        return info;
    }

    /// <summary>
    /// Marks a tool execution as complete and removes it from tracking.
    /// </summary>
    /// <param name="toolCallId">The tool call ID.</param>
    /// <param name="success">Whether the execution was successful.</param>
    /// <param name="result">The execution result.</param>
    /// <param name="error">The error if execution failed.</param>
    /// <returns>The execution info with completion data, or null if not found.</returns>
    public ToolExecutionInfo? RecordComplete(
        string toolCallId,
        bool success,
        object? result = null,
        object? error = null)
    {
        if (_executions.TryRemove(toolCallId, out var info))
        {
            info.Success = success;
            info.Result = result;
            info.Error = error;
            info.EndTime = DateTimeOffset.UtcNow;
            return info;
        }

        // If we don't have start info, create a minimal record
        return new ToolExecutionInfo
        {
            ToolCallId = toolCallId,
            ToolName = "unknown", // We don't have the name without the start event
            Success = success,
            Result = result,
            Error = error,
            EndTime = DateTimeOffset.UtcNow
        };
    }

    /// <summary>
    /// Clears all tracked executions.
    /// </summary>
    public void Clear()
    {
        _executions.Clear();
    }
}

/// <summary>
/// Information about a tool execution.
/// </summary>
internal sealed class ToolExecutionInfo
{
    /// <summary>
    /// Gets or sets the unique tool call ID.
    /// </summary>
    public required string ToolCallId { get; init; }

    /// <summary>
    /// Gets or sets the tool name.
    /// </summary>
    public required string ToolName { get; init; }

    /// <summary>
    /// Gets or sets the tool arguments.
    /// </summary>
    public object? Arguments { get; init; }

    /// <summary>
    /// Gets or sets the MCP server name.
    /// </summary>
    public string? McpServerName { get; init; }

    /// <summary>
    /// Gets or sets the MCP tool name.
    /// </summary>
    public string? McpToolName { get; init; }

    /// <summary>
    /// Gets or sets the parent tool call ID.
    /// </summary>
    public string? ParentToolCallId { get; init; }

    /// <summary>
    /// Gets or sets when the execution started.
    /// </summary>
    public DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// Gets or sets when the execution ended.
    /// </summary>
    public DateTimeOffset? EndTime { get; set; }

    /// <summary>
    /// Gets or sets whether the execution was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the execution result.
    /// </summary>
    public object? Result { get; set; }

    /// <summary>
    /// Gets or sets the error if execution failed.
    /// </summary>
    public object? Error { get; set; }
}
