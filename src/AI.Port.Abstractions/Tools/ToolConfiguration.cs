namespace AI.Port.Abstractions.Tools;

/// <summary>
/// Base class for tool configuration.
/// </summary>
public abstract class ToolConfiguration
{
    /// <summary>
    /// Gets the type of tool configuration.
    /// </summary>
    public abstract ToolConfigurationType Type { get; }
}

/// <summary>
/// Specifies the type of tool configuration.
/// </summary>
public enum ToolConfigurationType
{
    /// <summary>
    /// AI function tool (inline function).
    /// </summary>
    AIFunction,

    /// <summary>
    /// MCP server configuration from JSON.
    /// </summary>
    McpServerJson,

    /// <summary>
    /// MCP server configuration with individual settings.
    /// </summary>
    McpServer
}
