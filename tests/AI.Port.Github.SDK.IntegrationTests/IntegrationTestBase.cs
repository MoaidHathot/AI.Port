using AI.Port.Abstractions;
using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Configuration;

namespace AI.Port.Github.SDK.IntegrationTests;

/// <summary>
/// Base class for integration tests that provides common configuration builders.
/// </summary>
public abstract class IntegrationTestBase
{
    /// <summary>
    /// Creates a basic configuration builder with GitHub authentication.
    /// </summary>
    protected static AIPortConfigurationBuilder CreateBasicConfigBuilder()
    {
        return new AIPortConfigurationBuilder()
            .UseGitHubAuthentication();
    }

    /// <summary>
    /// Creates a configuration builder with a simple agent.
    /// </summary>
    protected static AIPortConfigurationBuilder CreateConfigWithAgent(
        string agentName = "test-agent",
        string model = "gpt-4o",
        Action<AgentConfigurationBuilder>? configure = null)
    {
        return new AIPortConfigurationBuilder()
            .UseGitHubAuthentication()
            .AddAgent(agentName, builder =>
            {
                builder.WithModel(model);
                configure?.Invoke(builder);
            });
    }

    /// <summary>
    /// Creates a configuration with streaming enabled.
    /// </summary>
    protected static AIPortConfigurationBuilder CreateStreamingConfig(string agentName = "streaming-agent")
    {
        return CreateConfigWithAgent(agentName, "gpt-4o", builder =>
            builder.WithStreaming());
    }

    /// <summary>
    /// Creates a configuration with hooks.
    /// </summary>
    protected static AIPortConfigurationBuilder CreateConfigWithHooks(
        string agentName = "hooked-agent",
        Action<SessionHooksConfiguration>? configureHooks = null)
    {
        return CreateConfigWithAgent(agentName, "gpt-4o", builder =>
            builder.WithHooks(configureHooks ?? (_ => { })));
    }

    /// <summary>
    /// Creates a configuration with tools.
    /// </summary>
    protected static AIPortConfigurationBuilder CreateConfigWithTools(string agentName = "tool-agent")
    {
        return new AIPortConfigurationBuilder()
            .UseGitHubAuthentication()
            .AddTool((string input) => $"Echo: {input}", "echo", "Echoes the input")
            .AddTool((int a, int b) => a + b, "add", "Adds two numbers")
            .AddAgent(agentName, builder => builder.WithModel("gpt-4o"));
    }

    /// <summary>
    /// Creates a configuration with custom agents (sub-agents).
    /// </summary>
    protected static AIPortConfigurationBuilder CreateConfigWithCustomAgents(string agentName = "main-agent")
    {
        return CreateConfigWithAgent(agentName, "gpt-4o", builder =>
        {
            builder.WithCustomAgent("researcher", "You are a research assistant.", sub =>
            {
                sub.WithDisplayName("Research Agent")
                   .WithDescription("Explores and analyzes information")
                   .WithTools("search", "read");
            });
            builder.WithCustomAgent("editor", "You are a code editor.", sub =>
            {
                sub.WithDisplayName("Editor Agent")
                   .WithDescription("Makes code changes")
                   .WithTools("edit", "write");
            });
        });
    }

    /// <summary>
    /// Creates a configuration with infinite sessions enabled.
    /// </summary>
    protected static AIPortConfigurationBuilder CreateConfigWithInfiniteSessions(string agentName = "infinite-agent")
    {
        return CreateConfigWithAgent(agentName, "gpt-4o", builder =>
            builder.WithInfiniteSessions(true, 0.80, 0.95));
    }

    /// <summary>
    /// Creates a full configuration with all features.
    /// </summary>
    protected static AIPortConfigurationBuilder CreateFullFeaturedConfig()
    {
        return new AIPortConfigurationBuilder()
            .UseGitHubAuthentication()
            .WithGlobalAutoInvoke(true)
            .AddTool((string query) => $"Search results for: {query}", "search", "Searches for information")
            .AddAgent("full-agent", builder =>
            {
                builder
                    .WithModel("gpt-4o")
                    .WithStreaming()
                    .WithAutoInvoke()
                    .WithSystemMessage("You are a helpful assistant.")
                    .WithReasoningEffort("medium")
                    .WithInfiniteSessions()
                    .WithAvailableTools("search", "read", "write")
                    .WithExcludedTools("dangerous")
                    .WithCustomAgent("helper", "You help with tasks.", sub =>
                    {
                        sub.WithDisplayName("Helper Agent")
                           .WithDescription("Assists with various tasks");
                    })
                    .WithHooks(hooks =>
                    {
                        hooks.OnPreToolUse = async input =>
                            new PreToolUseOutput { PermissionDecision = "allow" };
                    });
            });
    }
}
