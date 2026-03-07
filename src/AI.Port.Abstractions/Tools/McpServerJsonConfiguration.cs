namespace AI.Port.Abstractions.Tools;

/// <summary>
/// Configuration for MCP servers loaded from a JSON configuration file.
/// </summary>
public sealed class McpServerJsonConfiguration : ToolConfiguration
{
    /// <inheritdoc />
    public override ToolConfigurationType Type => ToolConfigurationType.McpServerJson;

    /// <summary>
    /// Gets or sets the path to the JSON configuration file.
    /// </summary>
    public string? JsonFilePath { get; set; }

    /// <summary>
    /// Gets or sets the JSON content directly.
    /// </summary>
    public string? JsonContent { get; set; }

    /// <summary>
    /// Creates a configuration from a JSON file path.
    /// </summary>
    /// <param name="filePath">The path to the JSON configuration file.</param>
    public static McpServerJsonConfiguration FromFile(string filePath) => new()
    {
        JsonFilePath = filePath
    };

    /// <summary>
    /// Creates a configuration from JSON content.
    /// </summary>
    /// <param name="jsonContent">The JSON content.</param>
    public static McpServerJsonConfiguration FromJson(string jsonContent) => new()
    {
        JsonContent = jsonContent
    };
}
