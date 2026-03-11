using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using AI.Port.Abstractions;
using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Authentication;
using AI.Port.Abstractions.Configuration;
using AI.Port.Abstractions.Search;
using AI.Port.Abstractions.Sessions;
using AI.Port.Abstractions.Storage;
using AI.Port.Abstractions.Tools;
using GitHub.Copilot.SDK;
using Microsoft.Extensions.AI;
using AbstractSystemMessageMode = AI.Port.Abstractions.Agents.SystemMessageMode;

namespace AI.Port.Github.SDK;

/// <summary>
/// AI Port implementation using the GitHub Copilot SDK.
/// </summary>
public sealed class GitHubCopilotAIPort : IAIPort
{
    private readonly AIPortConfiguration _configuration;
    private readonly ConcurrentDictionary<string, GitHubCopilotAgentSession> _sessions = new();
    private readonly ISessionStorage _storage;
    private readonly ISessionSearchProvider _searchProvider;
    private CopilotClient? _client;
    private bool _disposed;

    internal GitHubCopilotAIPort(AIPortConfiguration configuration)
    {
        _configuration = configuration;
        _storage = configuration.SessionStorage ?? new InMemorySessionStorage();
        _searchProvider = configuration.SearchProvider ?? new KeywordSearchProvider(_storage);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Agents => _configuration.Agents.Select(a => a.Name).ToArray();

    /// <summary>
    /// Initializes the AI Port instance.
    /// </summary>
    internal async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var options = BuildClientOptions();
        _client = new CopilotClient(options);
        await _client.StartAsync();
    }

    private CopilotClientOptions BuildClientOptions()
    {
        var options = new CopilotClientOptions
        {
            AutoStart = false
        };

        if (_configuration.Authentication is GitHubAuthenticationConfiguration githubAuth)
        {
            if (!string.IsNullOrEmpty(githubAuth.GitHubToken))
            {
                options.GitHubToken = githubAuth.GitHubToken;
            }
            options.UseLoggedInUser = githubAuth.UseLoggedInUser;
        }

        return options;
    }

    private SessionConfig BuildSessionConfig(AgentConfiguration agent)
    {
        var config = new SessionConfig
        {
            Model = agent.Model,
            ReasoningEffort = agent.ReasoningEffort,
            Streaming = agent.Streaming
        };

        // Configure system message
        if (agent.SystemMessage is not null)
        {
            config.SystemMessage = new SystemMessageConfig
            {
                Mode = agent.SystemMessage.Mode == AbstractSystemMessageMode.Replace
                    ? GitHub.Copilot.SDK.SystemMessageMode.Replace
                    : GitHub.Copilot.SDK.SystemMessageMode.Append,
                Content = agent.SystemMessage.Content
            };
        }

        // Configure available/excluded tools
        if (agent.AvailableTools is not null)
        {
            config.AvailableTools = agent.AvailableTools.ToList();
        }

        if (agent.ExcludedTools is not null)
        {
            config.ExcludedTools = agent.ExcludedTools.ToList();
        }

        // Configure infinite sessions
        if (agent.InfiniteSessions is not null)
        {
            config.InfiniteSessions = new InfiniteSessionConfig
            {
                Enabled = agent.InfiniteSessions.Enabled,
                BackgroundCompactionThreshold = agent.InfiniteSessions.BackgroundCompactionThreshold,
                BufferExhaustionThreshold = agent.InfiniteSessions.BufferExhaustionThreshold
            };
        }

        // Configure BYOK provider
        if (_configuration.Authentication is BringYourOwnKeyAuthenticationConfiguration byok)
        {
            config.Provider = new ProviderConfig
            {
                Type = byok.ProviderType,
                BaseUrl = byok.BaseUrl,
                ApiKey = byok.ApiKey
            };
        }

        // Configure tools (AI functions)
        var tools = BuildTools();
        if (tools.Count > 0)
        {
            config.Tools = tools;
        }

        // Configure user input handler
        if (agent.OnUserInputRequest is not null)
        {
            config.OnUserInputRequest = async (request, _) =>
            {
                var abstractRequest = new Abstractions.Agents.UserInputRequest
                {
                    Question = request.Question,
                    Choices = request.Choices?.ToList(),
                    AllowFreeform = request.AllowFreeform ?? true
                };

                var response = await agent.OnUserInputRequest(abstractRequest);

                return new GitHub.Copilot.SDK.UserInputResponse
                {
                    Answer = response.Answer,
                    WasFreeform = response.WasFreeform
                };
            };
        }

        // Configure hooks
        if (agent.Hooks is not null)
        {
            config.Hooks = BuildHooks(agent.Hooks);
        }

        // Configure custom sub-agents
        if (agent.CustomAgents is not null && agent.CustomAgents.Count > 0)
        {
            config.CustomAgents = BuildCustomAgents(agent.CustomAgents);
        }

        // Configure per-agent MCP servers
        if (agent.McpServers is not null && agent.McpServers.Count > 0)
        {
            config.McpServers = BuildMcpServers(agent.McpServers);
        }

        // Configure permission handler (required by SDK)
        // Default to approving all permissions; users can override via hooks
        config.OnPermissionRequest = PermissionHandler.ApproveAll;

        return config;
    }

    /// <summary>
    /// Builds a <see cref="ResumeSessionConfig"/> that mirrors the given <see cref="SessionConfig"/>,
    /// ensuring resumed sessions retain the same tools, system message, hooks, MCP servers, etc.
    /// </summary>
    private static ResumeSessionConfig BuildResumeConfig(SessionConfig sessionConfig)
    {
        return new ResumeSessionConfig
        {
            Model = sessionConfig.Model,
            ReasoningEffort = sessionConfig.ReasoningEffort,
            Streaming = sessionConfig.Streaming,
            SystemMessage = sessionConfig.SystemMessage,
            Tools = sessionConfig.Tools,
            AvailableTools = sessionConfig.AvailableTools,
            ExcludedTools = sessionConfig.ExcludedTools,
            Provider = sessionConfig.Provider,
            OnPermissionRequest = sessionConfig.OnPermissionRequest,
            OnUserInputRequest = sessionConfig.OnUserInputRequest,
            Hooks = sessionConfig.Hooks,
            CustomAgents = sessionConfig.CustomAgents,
            McpServers = sessionConfig.McpServers,
            InfiniteSessions = sessionConfig.InfiniteSessions
        };
    }

    private List<AIFunction> BuildTools()
    {
        var tools = new List<AIFunction>();

        foreach (var toolConfig in _configuration.Tools)
        {
            if (toolConfig is AIFunctionConfiguration aiFuncConfig)
            {
                var aiFunction = Microsoft.Extensions.AI.AIFunctionFactory.Create(
                    aiFuncConfig.Handler,
                    aiFuncConfig.Name,
                    aiFuncConfig.Description);
                tools.Add(aiFunction);
            }
            // MCP servers are handled differently - they're configured via the CLI
        }

        return tools;
    }

    private List<CustomAgentConfig> BuildCustomAgents(IReadOnlyList<CustomAgentConfiguration> customAgents)
    {
        var agents = new List<CustomAgentConfig>();

        foreach (var agent in customAgents)
        {
            var config = new CustomAgentConfig
            {
                Name = agent.Name,
                Prompt = agent.Prompt,
                DisplayName = agent.DisplayName,
                Description = agent.Description,
                Tools = agent.Tools?.ToList(),
                Infer = agent.Infer
            };

            // Configure per-agent MCP servers
            if (agent.McpServers is not null && agent.McpServers.Count > 0)
            {
                config.McpServers = BuildMcpServers(agent.McpServers);
            }

            agents.Add(config);
        }

        return agents;
    }

    private Dictionary<string, object> BuildMcpServers(IReadOnlyDictionary<string, McpServerConfiguration> mcpServers)
    {
        var servers = new Dictionary<string, object>();

        foreach (var (name, server) in mcpServers)
        {
            var config = new McpLocalServerConfig
            {
                Type = "local",
                Command = server.Command,
                Cwd = server.WorkingDirectory
            };

            if (server.Arguments is not null)
            {
                config.Args = server.Arguments.ToList();
            }

            if (server.Environment is not null)
            {
                config.Env = server.Environment.ToDictionary(kv => kv.Key, kv => kv.Value);
            }

            servers[name] = config;
        }

        return servers;
    }

    private SessionHooks BuildHooks(SessionHooksConfiguration hooksConfig)
    {
        var hooks = new SessionHooks();

        if (hooksConfig.OnPreToolUse is not null)
        {
            hooks.OnPreToolUse = async (input, _) =>
            {
                var toolArgs = new Dictionary<string, object?>();
                if (input.ToolArgs is IDictionary<string, object?> dict)
                {
                    foreach (var kv in dict)
                    {
                        toolArgs[kv.Key] = kv.Value;
                    }
                }

                var abstractInput = new PreToolUseInput
                {
                    ToolName = input.ToolName,
                    ToolArgs = toolArgs
                };

                var output = await hooksConfig.OnPreToolUse(abstractInput);

                return new GitHub.Copilot.SDK.PreToolUseHookOutput
                {
                    PermissionDecision = output.PermissionDecision,
                    ModifiedArgs = output.ModifiedArgs?.ToDictionary(kv => kv.Key, kv => kv.Value),
                    AdditionalContext = output.AdditionalContext
                };
            };
        }

        if (hooksConfig.OnPostToolUse is not null)
        {
            hooks.OnPostToolUse = async (input, _) =>
            {
                var abstractInput = new PostToolUseInput
                {
                    ToolName = input.ToolName,
                    ToolResult = input.ToolResult
                };

                var output = await hooksConfig.OnPostToolUse(abstractInput);

                return new GitHub.Copilot.SDK.PostToolUseHookOutput
                {
                    AdditionalContext = output.AdditionalContext
                };
            };
        }

        if (hooksConfig.OnUserPromptSubmitted is not null)
        {
            hooks.OnUserPromptSubmitted = async (input, _) =>
            {
                var abstractInput = new UserPromptSubmittedInput
                {
                    Prompt = input.Prompt
                };

                var output = await hooksConfig.OnUserPromptSubmitted(abstractInput);

                return new GitHub.Copilot.SDK.UserPromptSubmittedHookOutput
                {
                    ModifiedPrompt = output.ModifiedPrompt
                };
            };
        }

        if (hooksConfig.OnSessionStart is not null)
        {
            hooks.OnSessionStart = async (input, _) =>
            {
                var abstractInput = new SessionStartInput
                {
                    Source = input.Source
                };

                var output = await hooksConfig.OnSessionStart(abstractInput);

                return new GitHub.Copilot.SDK.SessionStartHookOutput
                {
                    AdditionalContext = output.AdditionalContext
                };
            };
        }

        if (hooksConfig.OnSessionEnd is not null)
        {
            hooks.OnSessionEnd = async (input, _) =>
            {
                var abstractInput = new SessionEndInput
                {
                    Reason = input.Reason
                };

                await hooksConfig.OnSessionEnd(abstractInput);
                return null;
            };
        }

        if (hooksConfig.OnErrorOccurred is not null)
        {
            hooks.OnErrorOccurred = async (input, _) =>
            {
                var abstractInput = new ErrorOccurredInput
                {
                    Error = input.Error,
                    ErrorContext = input.ErrorContext
                };

                var output = await hooksConfig.OnErrorOccurred(abstractInput);

                return new GitHub.Copilot.SDK.ErrorOccurredHookOutput
                {
                    ErrorHandling = output.ErrorHandling
                };
            };
        }

        return hooks;
    }

    /// <inheritdoc />
    public Task<AgentResponse> InvokeAsync(string agentName, string prompt, CancellationToken cancellationToken = default)
    {
        return InvokeAsync(agentName, new AgentInvocationOptions { Prompt = prompt }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AgentResponse> InvokeAsync(string agentName, AgentInvocationOptions options, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var session = await GetOrCreateSessionAsync(agentName, options.SessionId, null, cancellationToken);
        return await session.SendAsync(options, cancellationToken);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<AgentResponseChunk> InvokeStreamingAsync(string agentName, string prompt, CancellationToken cancellationToken = default)
    {
        return InvokeStreamingAsync(agentName, new AgentInvocationOptions { Prompt = prompt }, cancellationToken);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<AgentResponseChunk> InvokeStreamingAsync(
        string agentName,
        AgentInvocationOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var session = await GetOrCreateSessionAsync(agentName, options.SessionId, null, cancellationToken);

        await foreach (var chunk in session.SendStreamingAsync(options, cancellationToken))
        {
            yield return chunk;
        }
    }

    /// <inheritdoc />
    public async Task<IAgentSession> GetSessionAsync(string agentName, string? sessionId = null, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return await GetOrCreateSessionAsync(agentName, sessionId, null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IAgentSession> GetSessionAsync(string agentName, SessionCreateOptions options, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return await GetOrCreateSessionAsync(agentName, null, options, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SessionListResult> ListSessionsAsync(
        string agentName,
        SessionListOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return await _storage.ListSessionsAsync(agentName, options, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SessionInfo?> GetSessionInfoAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return await _storage.GetSessionAsync(sessionId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        // Remove from in-memory cache
        if (_sessions.TryRemove(sessionId, out var session))
        {
            await session.DisposeAsync();
        }

        // Remove from storage
        await _storage.DeleteSessionAsync(sessionId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SearchResult>> SearchSessionsAsync(
        string agentName,
        string query,
        string? resourceId = null,
        SearchOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return await _searchProvider.SearchAcrossSessionsAsync(agentName, query, resourceId, options, cancellationToken);
    }

    private async Task<GitHubCopilotAgentSession> GetOrCreateSessionAsync(
        string agentName,
        string? sessionId,
        SessionCreateOptions? createOptions,
        CancellationToken cancellationToken)
    {
        var agent = GetAgentConfiguration(agentName);

        if (sessionId is not null && _sessions.TryGetValue(sessionId, out var existingSession))
        {
            return existingSession;
        }

        if (_client is null)
        {
            throw new InvalidOperationException("AI Port has not been initialized.");
        }

        var sessionConfig = BuildSessionConfig(agent);
        CopilotSession copilotSession;

        if (sessionId is not null)
        {
            // Resume an existing session with the same configuration as a new session
            var resumeConfig = BuildResumeConfig(sessionConfig);
            copilotSession = await _client.ResumeSessionAsync(sessionId, resumeConfig, cancellationToken);
        }
        else
        {
            copilotSession = await _client.CreateSessionAsync(sessionConfig);
        }

        var now = DateTimeOffset.UtcNow;
        var metadata = createOptions?.Metadata?.ToDictionary(kv => kv.Key, kv => kv.Value);

        // Create session info for storage
        var sessionInfo = new SessionInfo
        {
            SessionId = copilotSession.SessionId,
            AgentName = agentName,
            ResourceId = createOptions?.ResourceId,
            Title = createOptions?.Title,
            Metadata = metadata,
            CreatedAt = now,
            UpdatedAt = now,
            MessageCount = 0
        };

        // Save to storage
        await _storage.SaveSessionAsync(sessionInfo, cancellationToken);

        var session = new GitHubCopilotAgentSession(agentName, copilotSession, _storage, _searchProvider, sessionInfo);
        _sessions[session.SessionId] = session;

        return session;
    }

    private AgentConfiguration GetAgentConfiguration(string agentName)
    {
        return _configuration.Agents.FirstOrDefault(a => a.Name == agentName)
            ?? throw new ArgumentException($"Agent '{agentName}' not found.", nameof(agentName));
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        // Dispose all sessions
        foreach (var session in _sessions.Values)
        {
            await session.DisposeAsync();
        }
        _sessions.Clear();

        // Stop and dispose the client
        if (_client is not null)
        {
            await _client.StopAsync();
            await _client.DisposeAsync();
        }
    }
}
