namespace AI.Port.Abstractions.Tools;

/// <summary>
/// Fluent builder for creating <see cref="McpServerConfiguration"/>.
/// </summary>
public sealed class McpServerConfigurationBuilder
{
    private readonly McpServerConfiguration _configuration;

    /// <summary>
    /// Creates a new MCP server configuration builder.
    /// </summary>
    /// <param name="name">The server name.</param>
    /// <param name="command">The command to execute.</param>
    public McpServerConfigurationBuilder(string name, string command)
    {
        _configuration = new McpServerConfiguration
        {
            Name = name,
            Command = command
        };
    }

    /// <summary>
    /// Sets the command arguments.
    /// </summary>
    /// <param name="arguments">The command arguments.</param>
    public McpServerConfigurationBuilder WithArguments(params string[] arguments)
    {
        _configuration.Arguments = arguments;
        return this;
    }

    /// <summary>
    /// Sets an environment variable.
    /// </summary>
    /// <param name="key">The environment variable name.</param>
    /// <param name="value">The environment variable value.</param>
    public McpServerConfigurationBuilder WithEnvironment(string key, string value)
    {
        var env = _configuration.Environment as Dictionary<string, string>
            ?? new Dictionary<string, string>();
        env[key] = value;
        _configuration.Environment = env;
        return this;
    }

    /// <summary>
    /// Sets multiple environment variables.
    /// </summary>
    /// <param name="environment">The environment variables.</param>
    public McpServerConfigurationBuilder WithEnvironment(IReadOnlyDictionary<string, string> environment)
    {
        _configuration.Environment = environment;
        return this;
    }

    /// <summary>
    /// Sets the working directory.
    /// </summary>
    /// <param name="workingDirectory">The working directory path.</param>
    public McpServerConfigurationBuilder WithWorkingDirectory(string workingDirectory)
    {
        _configuration.WorkingDirectory = workingDirectory;
        return this;
    }

    /// <summary>
    /// Builds the MCP server configuration.
    /// </summary>
    public McpServerConfiguration Build() => _configuration;
}
