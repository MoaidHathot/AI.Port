namespace AI.Port.Abstractions.Tools;

/// <summary>
/// Configuration for an individual MCP server.
/// </summary>
public sealed class McpServerConfiguration : ToolConfiguration
{
    /// <inheritdoc />
    public override ToolConfigurationType Type => ToolConfigurationType.McpServer;

    /// <summary>
    /// Gets or sets the server name/identifier.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the server command to execute.
    /// </summary>
    public required string Command { get; set; }

    /// <summary>
    /// Gets or sets the command arguments.
    /// </summary>
    public IReadOnlyList<string>? Arguments { get; set; }

    /// <summary>
    /// Gets or sets environment variables for the server process.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Environment { get; set; }

    /// <summary>
    /// Gets or sets the working directory for the server process.
    /// </summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>
    /// Creates a new MCP server configuration.
    /// </summary>
    /// <param name="name">The server name.</param>
    /// <param name="command">The command to execute.</param>
    /// <param name="arguments">Optional command arguments.</param>
    public static McpServerConfiguration Create(string name, string command, params string[] arguments) => new()
    {
        Name = name,
        Command = command,
        Arguments = arguments.Length > 0 ? arguments : null
    };
}
