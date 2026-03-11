using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Authentication;
using AI.Port.Abstractions.Search;
using AI.Port.Abstractions.Storage;
using AI.Port.Abstractions.Tools;

namespace AI.Port.Abstractions.Configuration;

/// <summary>
/// Fluent builder for creating <see cref="AIPortConfiguration"/>.
/// </summary>
public sealed class AIPortConfigurationBuilder
{
    private AuthenticationConfiguration? _authentication;
    private readonly List<AgentConfiguration> _agents = [];
    private readonly List<ToolConfiguration> _tools = [];
    private bool _globalAutoInvoke;
    private ISessionStorage? _sessionStorage;
    private ISessionSearchProvider? _searchProvider;

    /// <summary>
    /// Configures authentication using GitHub.com (logged-in user).
    /// </summary>
    public AIPortConfigurationBuilder UseGitHubAuthentication()
    {
        _authentication = GitHubAuthenticationConfiguration.UseLoggedIn();
        return this;
    }

    /// <summary>
    /// Configures authentication using a GitHub token.
    /// </summary>
    /// <param name="token">The GitHub token.</param>
    public AIPortConfigurationBuilder UseGitHubAuthentication(string token)
    {
        _authentication = GitHubAuthenticationConfiguration.WithToken(token);
        return this;
    }

    /// <summary>
    /// Configures authentication using bring-your-own-key.
    /// </summary>
    /// <param name="configuration">The BYOK configuration.</param>
    public AIPortConfigurationBuilder UseBringYourOwnKey(BringYourOwnKeyAuthenticationConfiguration configuration)
    {
        _authentication = configuration;
        return this;
    }

    /// <summary>
    /// Configures authentication using OpenAI directly.
    /// </summary>
    /// <param name="apiKey">The OpenAI API key.</param>
    /// <param name="baseUrl">Optional custom base URL.</param>
    public AIPortConfigurationBuilder UseOpenAI(string apiKey, string? baseUrl = null)
    {
        _authentication = BringYourOwnKeyAuthenticationConfiguration.OpenAI(apiKey, baseUrl);
        return this;
    }

    /// <summary>
    /// Configures authentication using Azure OpenAI.
    /// </summary>
    /// <param name="baseUrl">The Azure OpenAI endpoint URL.</param>
    /// <param name="apiKey">The Azure OpenAI API key.</param>
    public AIPortConfigurationBuilder UseAzureOpenAI(string baseUrl, string apiKey)
    {
        _authentication = BringYourOwnKeyAuthenticationConfiguration.AzureOpenAI(baseUrl, apiKey);
        return this;
    }

    /// <summary>
    /// Configures authentication using Anthropic directly.
    /// </summary>
    /// <param name="apiKey">The Anthropic API key.</param>
    /// <param name="baseUrl">Optional custom base URL.</param>
    public AIPortConfigurationBuilder UseAnthropic(string apiKey, string? baseUrl = null)
    {
        _authentication = BringYourOwnKeyAuthenticationConfiguration.Anthropic(apiKey, baseUrl);
        return this;
    }

    /// <summary>
    /// Configures a custom authentication provider.
    /// </summary>
    /// <param name="providerType">The provider type.</param>
    /// <param name="baseUrl">The API base URL.</param>
    /// <param name="apiKey">The API key.</param>
    public AIPortConfigurationBuilder UseCustomProvider(string providerType, string baseUrl, string apiKey)
    {
        _authentication = BringYourOwnKeyAuthenticationConfiguration.Custom(providerType, baseUrl, apiKey);
        return this;
    }

    /// <summary>
    /// Sets whether agents should be auto-invoked globally.
    /// </summary>
    /// <param name="autoInvoke">True to enable auto-invoke globally.</param>
    public AIPortConfigurationBuilder WithGlobalAutoInvoke(bool autoInvoke = true)
    {
        _globalAutoInvoke = autoInvoke;
        return this;
    }

    /// <summary>
    /// Adds an agent configuration.
    /// </summary>
    /// <param name="configuration">The agent configuration.</param>
    public AIPortConfigurationBuilder AddAgent(AgentConfiguration configuration)
    {
        _agents.Add(configuration);
        return this;
    }

    /// <summary>
    /// Adds an agent using a configuration action.
    /// </summary>
    /// <param name="name">The agent name.</param>
    /// <param name="configure">The configuration action.</param>
    public AIPortConfigurationBuilder AddAgent(string name, Action<AgentConfigurationBuilder> configure)
    {
        var builder = new AgentConfigurationBuilder(name);
        configure(builder);
        _agents.Add(builder.Build());
        return this;
    }

    /// <summary>
    /// Adds an AI function tool.
    /// </summary>
    /// <param name="handler">The function handler.</param>
    /// <param name="name">The function name.</param>
    /// <param name="description">The function description.</param>
    public AIPortConfigurationBuilder AddTool(Delegate handler, string name, string description)
    {
        _tools.Add(AIFunctionConfiguration.Create(handler, name, description));
        return this;
    }

    /// <summary>
    /// Adds an AI function tool configuration.
    /// </summary>
    /// <param name="configuration">The AI function configuration.</param>
    public AIPortConfigurationBuilder AddTool(AIFunctionConfiguration configuration)
    {
        _tools.Add(configuration);
        return this;
    }

    /// <summary>
    /// Adds MCP servers from a JSON configuration file.
    /// </summary>
    /// <param name="filePath">The path to the JSON configuration file.</param>
    public AIPortConfigurationBuilder AddMcpServersFromFile(string filePath)
    {
        _tools.Add(McpServerJsonConfiguration.FromFile(filePath));
        return this;
    }

    /// <summary>
    /// Adds MCP servers from JSON content.
    /// </summary>
    /// <param name="jsonContent">The JSON content.</param>
    public AIPortConfigurationBuilder AddMcpServersFromJson(string jsonContent)
    {
        _tools.Add(McpServerJsonConfiguration.FromJson(jsonContent));
        return this;
    }

    /// <summary>
    /// Adds an MCP server.
    /// </summary>
    /// <param name="name">The server name.</param>
    /// <param name="command">The command to execute.</param>
    /// <param name="arguments">Optional command arguments.</param>
    public AIPortConfigurationBuilder AddMcpServer(string name, string command, params string[] arguments)
    {
        _tools.Add(McpServerConfiguration.Create(name, command, arguments));
        return this;
    }

    /// <summary>
    /// Adds an MCP server configuration.
    /// </summary>
    /// <param name="configuration">The MCP server configuration.</param>
    public AIPortConfigurationBuilder AddMcpServer(McpServerConfiguration configuration)
    {
        _tools.Add(configuration);
        return this;
    }

    /// <summary>
    /// Adds an MCP server using a configuration action.
    /// </summary>
    /// <param name="name">The server name.</param>
    /// <param name="command">The command to execute.</param>
    /// <param name="configure">The configuration action.</param>
    public AIPortConfigurationBuilder AddMcpServer(string name, string command, Action<McpServerConfigurationBuilder> configure)
    {
        var builder = new McpServerConfigurationBuilder(name, command);
        configure(builder);
        _tools.Add(builder.Build());
        return this;
    }

    /// <summary>
    /// Configures the session storage provider.
    /// </summary>
    /// <param name="storage">The session storage provider.</param>
    public AIPortConfigurationBuilder WithSessionStorage(ISessionStorage storage)
    {
        _sessionStorage = storage ?? throw new ArgumentNullException(nameof(storage));
        return this;
    }

    /// <summary>
    /// Configures JSON file-based session storage.
    /// </summary>
    /// <param name="directoryPath">The directory to store session files in.</param>
    public AIPortConfigurationBuilder WithJsonFileSessionStorage(string directoryPath)
    {
        _sessionStorage = new JsonFileSessionStorage(directoryPath);
        return this;
    }

    /// <summary>
    /// Configures the session search provider.
    /// </summary>
    /// <param name="searchProvider">The search provider.</param>
    public AIPortConfigurationBuilder WithSearchProvider(ISessionSearchProvider searchProvider)
    {
        _searchProvider = searchProvider ?? throw new ArgumentNullException(nameof(searchProvider));
        return this;
    }

    /// <summary>
    /// Builds the configuration.
    /// </summary>
    public AIPortConfiguration Build()
    {
        return new AIPortConfiguration
        {
            Authentication = _authentication,
            Agents = _agents.ToArray(),
            GlobalAutoInvoke = _globalAutoInvoke,
            Tools = _tools.ToArray(),
            SessionStorage = _sessionStorage,
            SearchProvider = _searchProvider
        };
    }
}
