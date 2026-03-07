using AI.Port.Abstractions;
using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Authentication;
using AI.Port.Abstractions.Configuration;
using AI.Port.Abstractions.Tools;
using FluentAssertions;
using Xunit;

namespace AI.Port.Github.SDK.IntegrationTests;

/// <summary>
/// Integration tests for configuration building and validation.
/// Tests that configuration builders produce correct and complete configurations.
/// </summary>
public class ConfigurationIntegrationTests : IntegrationTestBase
{
    #region Authentication Configuration Tests

    [Fact]
    public void GitHubAuthentication_LoggedIn_ShouldCreateCorrectConfig()
    {
        // Arrange & Act
        var config = GitHubAuthenticationConfiguration.UseLoggedIn();

        // Assert
        config.UseLoggedInUser.Should().BeTrue();
        config.GitHubToken.Should().BeNull();
    }

    [Fact]
    public void GitHubAuthentication_WithToken_ShouldCreateCorrectConfig()
    {
        // Arrange & Act
        var config = GitHubAuthenticationConfiguration.WithToken("ghp_test123");

        // Assert
        config.UseLoggedInUser.Should().BeFalse();
        config.GitHubToken.Should().Be("ghp_test123");
    }

    [Fact]
    public void BYOKAuthentication_OpenAI_ShouldCreateCorrectConfig()
    {
        // Arrange & Act
        var config = BringYourOwnKeyAuthenticationConfiguration.OpenAI("sk-test");

        // Assert
        config.ProviderType.Should().Be("openai");
        config.ApiKey.Should().Be("sk-test");
        // Default OpenAI base URL is provided by the SDK
        config.BaseUrl.Should().Be("https://api.openai.com/v1");
    }

    [Fact]
    public void BYOKAuthentication_OpenAI_WithBaseUrl_ShouldCreateCorrectConfig()
    {
        // Arrange & Act
        var config = BringYourOwnKeyAuthenticationConfiguration.OpenAI("sk-test", "https://custom.openai.com");

        // Assert
        config.ProviderType.Should().Be("openai");
        config.ApiKey.Should().Be("sk-test");
        config.BaseUrl.Should().Be("https://custom.openai.com");
    }

    [Fact]
    public void BYOKAuthentication_AzureOpenAI_ShouldCreateCorrectConfig()
    {
        // Arrange & Act
        var config = BringYourOwnKeyAuthenticationConfiguration.AzureOpenAI(
            "https://myresource.openai.azure.com",
            "my-azure-key");

        // Assert
        config.ProviderType.Should().Be("azure");
        config.BaseUrl.Should().Be("https://myresource.openai.azure.com");
        config.ApiKey.Should().Be("my-azure-key");
    }

    [Fact]
    public void BYOKAuthentication_Anthropic_ShouldCreateCorrectConfig()
    {
        // Arrange & Act
        var config = BringYourOwnKeyAuthenticationConfiguration.Anthropic("anthropic-key");

        // Assert
        config.ProviderType.Should().Be("anthropic");
        config.ApiKey.Should().Be("anthropic-key");
    }

    [Fact]
    public void BYOKAuthentication_Custom_ShouldCreateCorrectConfig()
    {
        // Arrange & Act
        var config = BringYourOwnKeyAuthenticationConfiguration.Custom(
            "llama",
            "https://api.llama.ai",
            "llama-key");

        // Assert
        config.ProviderType.Should().Be("llama");
        config.BaseUrl.Should().Be("https://api.llama.ai");
        config.ApiKey.Should().Be("llama-key");
    }

    #endregion

    #region Tool Configuration Tests

    [Fact]
    public void AIFunctionConfiguration_Create_ShouldSetProperties()
    {
        // Arrange
        Func<string, int> handler = s => s.Length;

        // Act
        var config = AIFunctionConfiguration.Create(handler, "string_length", "Returns string length");

        // Assert
        config.Name.Should().Be("string_length");
        config.Description.Should().Be("Returns string length");
        config.Handler.Should().Be(handler);
    }

    [Fact]
    public void McpServerConfiguration_Create_ShouldSetProperties()
    {
        // Arrange & Act
        var config = McpServerConfiguration.Create("test-server", "npx", "-y", "@test/server");

        // Assert
        config.Name.Should().Be("test-server");
        config.Command.Should().Be("npx");
        config.Arguments.Should().BeEquivalentTo(new[] { "-y", "@test/server" });
    }

    [Fact]
    public void McpServerConfigurationBuilder_FullConfiguration_ShouldSetAllProperties()
    {
        // Arrange & Act
        var builder = new McpServerConfigurationBuilder("db-server", "node");
        var config = builder
            .WithArguments("server.js", "--port", "5432")
            .WithWorkingDirectory("/app/servers")
            .WithEnvironment("DB_HOST", "localhost")
            .WithEnvironment("DB_PORT", "5432")
            .Build();

        // Assert
        config.Name.Should().Be("db-server");
        config.Command.Should().Be("node");
        config.Arguments.Should().BeEquivalentTo(new[] { "server.js", "--port", "5432" });
        config.WorkingDirectory.Should().Be("/app/servers");
        config.Environment.Should().ContainKey("DB_HOST").WhoseValue.Should().Be("localhost");
        config.Environment.Should().ContainKey("DB_PORT").WhoseValue.Should().Be("5432");
    }

    #endregion

    #region Agent Configuration Tests

    [Fact]
    public void AgentConfiguration_AllProperties_ShouldBeSettable()
    {
        // Arrange & Act
        var config = new AgentConfigurationBuilder("test-agent")
            .WithModel("gpt-4o")
            .WithReasoningEffort("high")
            .WithAutoInvoke()
            .WithStreaming()
            .WithSystemMessage("You are helpful.")
            .WithAvailableTools("tool1", "tool2")
            .WithExcludedTools("dangerous")
            .WithInfiniteSessions(true, 0.75, 0.90)
            .Build();

        // Assert
        config.Name.Should().Be("test-agent");
        config.Model.Should().Be("gpt-4o");
        config.ReasoningEffort.Should().Be("high");
        config.CanAutoInvoke.Should().BeTrue();
        config.Streaming.Should().BeTrue();
        config.SystemMessage!.Content.Should().Be("You are helpful.");
        config.AvailableTools.Should().BeEquivalentTo(new[] { "tool1", "tool2" });
        config.ExcludedTools.Should().BeEquivalentTo(new[] { "dangerous" });
        config.InfiniteSessions!.Enabled.Should().BeTrue();
        config.InfiniteSessions.BackgroundCompactionThreshold.Should().Be(0.75);
        config.InfiniteSessions.BufferExhaustionThreshold.Should().Be(0.90);
    }

    [Fact]
    public void AgentConfiguration_WithoutInfiniteSessions_ShouldDisable()
    {
        // Arrange & Act
        var config = new AgentConfigurationBuilder("test-agent")
            .WithModel("gpt-4o")
            .WithoutInfiniteSessions()
            .Build();

        // Assert
        config.InfiniteSessions!.Enabled.Should().BeFalse();
    }

    [Fact]
    public void AgentConfiguration_SystemMessageModes_ShouldWork()
    {
        // Arrange & Act
        var appendConfig = new AgentConfigurationBuilder("append-agent")
            .WithSystemMessage("Appended message", SystemMessageMode.Append)
            .Build();

        var replaceConfig = new AgentConfigurationBuilder("replace-agent")
            .WithSystemMessage("Replaced message", SystemMessageMode.Replace)
            .Build();

        // Assert
        appendConfig.SystemMessage!.Mode.Should().Be(SystemMessageMode.Append);
        replaceConfig.SystemMessage!.Mode.Should().Be(SystemMessageMode.Replace);
    }

    #endregion

    #region Custom Agent Configuration Tests

    [Fact]
    public void CustomAgentConfiguration_AllProperties_ShouldBeSettable()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("researcher", "You research topics.")
            .WithDisplayName("Research Agent")
            .WithDescription("Explores and analyzes information")
            .WithTools("search", "read", "summarize")
            .WithoutInfer()
            .Build();

        // Assert
        config.Name.Should().Be("researcher");
        config.Prompt.Should().Be("You research topics.");
        config.DisplayName.Should().Be("Research Agent");
        config.Description.Should().Be("Explores and analyzes information");
        config.Tools.Should().BeEquivalentTo(new[] { "search", "read", "summarize" });
        config.Infer.Should().BeFalse();
    }

    [Fact]
    public void CustomAgentConfiguration_DefaultInfer_ShouldBeTrue()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("auto-agent", "Auto-selected agent.")
            .Build();

        // Assert
        config.Infer.Should().BeTrue();
    }

    [Fact]
    public void CustomAgentConfiguration_WithMcpServers_ShouldConfigure()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("db-agent", "Database expert.")
            .WithMcpServer("postgres", "npx", "-y", "@mcp/postgres")
            .WithMcpServer("mysql", "node", mcp =>
            {
                mcp.WithArguments("mysql-server.js")
                   .WithEnvironment("DB_HOST", "localhost");
            })
            .Build();

        // Assert
        config.McpServers.Should().HaveCount(2);
        config.McpServers!["postgres"].Command.Should().Be("npx");
        config.McpServers["mysql"].Environment.Should().ContainKey("DB_HOST");
    }

    #endregion

    #region Session Hooks Configuration Tests

    [Fact]
    public void SessionHooksConfiguration_PreToolUse_ShouldBeInvokable()
    {
        // Arrange
        var hooks = new SessionHooksConfiguration
        {
            OnPreToolUse = async input =>
            {
                if (input.ToolName == "dangerous")
                {
                    return new PreToolUseOutput { PermissionDecision = "deny" };
                }
                return new PreToolUseOutput { PermissionDecision = "allow" };
            }
        };

        // Act
        var allowResult = hooks.OnPreToolUse!(new PreToolUseInput
        {
            ToolName = "safe_tool",
            ToolArgs = new Dictionary<string, object?>()
        }).GetAwaiter().GetResult();

        var denyResult = hooks.OnPreToolUse!(new PreToolUseInput
        {
            ToolName = "dangerous",
            ToolArgs = new Dictionary<string, object?>()
        }).GetAwaiter().GetResult();

        // Assert
        allowResult.PermissionDecision.Should().Be("allow");
        denyResult.PermissionDecision.Should().Be("deny");
    }

    [Fact]
    public void SessionHooksConfiguration_PostToolUse_ShouldBeInvokable()
    {
        // Arrange
        var hooks = new SessionHooksConfiguration
        {
            OnPostToolUse = async input =>
            {
                return new PostToolUseOutput
                {
                    AdditionalContext = $"Tool {input.ToolName} completed successfully."
                };
            }
        };

        // Act
        var result = hooks.OnPostToolUse!(new PostToolUseInput
        {
            ToolName = "search",
            ToolResult = "Search results"
        }).GetAwaiter().GetResult();

        // Assert
        result.AdditionalContext.Should().Be("Tool search completed successfully.");
    }

    [Fact]
    public void SessionHooksConfiguration_UserPromptSubmitted_CanModifyPrompt()
    {
        // Arrange
        var hooks = new SessionHooksConfiguration
        {
            OnUserPromptSubmitted = async input =>
            {
                return new UserPromptSubmittedOutput
                {
                    ModifiedPrompt = $"[Modified] {input.Prompt}"
                };
            }
        };

        // Act
        var result = hooks.OnUserPromptSubmitted!(new UserPromptSubmittedInput
        {
            Prompt = "Original prompt"
        }).GetAwaiter().GetResult();

        // Assert
        result.ModifiedPrompt.Should().Be("[Modified] Original prompt");
    }

    [Fact]
    public void SessionHooksConfiguration_SessionStart_ShouldBeInvokable()
    {
        // Arrange
        var hooks = new SessionHooksConfiguration
        {
            OnSessionStart = async input =>
            {
                return new SessionStartOutput
                {
                    AdditionalContext = $"Session started: {input.Source}"
                };
            }
        };

        // Act
        var result = hooks.OnSessionStart!(new SessionStartInput
        {
            Source = "new"
        }).GetAwaiter().GetResult();

        // Assert
        result.AdditionalContext.Should().Be("Session started: new");
    }

    [Fact]
    public void SessionHooksConfiguration_ErrorOccurred_ShouldReturnHandling()
    {
        // Arrange
        var hooks = new SessionHooksConfiguration
        {
            OnErrorOccurred = async input =>
            {
                if (input.Error.Contains("timeout"))
                {
                    return new ErrorOccurredOutput { ErrorHandling = "retry" };
                }
                return new ErrorOccurredOutput { ErrorHandling = "abort" };
            }
        };

        // Act
        var retryResult = hooks.OnErrorOccurred!(new ErrorOccurredInput
        {
            Error = "Connection timeout",
            ErrorContext = "api_call"
        }).GetAwaiter().GetResult();

        var abortResult = hooks.OnErrorOccurred!(new ErrorOccurredInput
        {
            Error = "Invalid response",
            ErrorContext = "parsing"
        }).GetAwaiter().GetResult();

        // Assert
        retryResult.ErrorHandling.Should().Be("retry");
        abortResult.ErrorHandling.Should().Be("abort");
    }

    #endregion

    #region Complete Configuration Tests

    [Fact]
    public void AIPortConfiguration_StaticBuilder_ShouldWork()
    {
        // Arrange & Act
        var config = AIPortConfiguration.CreateBuilder()
            .UseGitHubAuthentication()
            .AddAgent("test", a => a.WithModel("gpt-4o"))
            .Build();

        // Assert
        config.Should().NotBeNull();
        config.Agents.Should().HaveCount(1);
    }

    [Fact]
    public void AIPortConfiguration_MultipleToolTypes_ShouldCoexist()
    {
        // Arrange & Act
        var config = new AIPortConfigurationBuilder()
            .UseGitHubAuthentication()
            .AddTool((string s) => s.ToUpper(), "uppercase", "Converts to uppercase")
            .AddMcpServer("web", "npx", "-y", "@mcp/web")
            .AddAgent("test", a => a.WithModel("gpt-4o"))
            .Build();

        // Assert
        config.Tools.Should().HaveCount(2);
        config.Tools[0].Should().BeOfType<AIFunctionConfiguration>();
        config.Tools[1].Should().BeOfType<McpServerConfiguration>();
    }

    [Fact]
    public void AIPortConfiguration_AgentWithAllFeatures_ShouldBuildCorrectly()
    {
        // Arrange & Act
        var config = new AIPortConfigurationBuilder()
            .UseGitHubAuthentication()
            .WithGlobalAutoInvoke(true)
            .AddAgent("complete-agent", agent =>
            {
                agent
                    .WithModel("claude-sonnet-4")
                    .WithStreaming()
                    .WithAutoInvoke()
                    .WithReasoningEffort("high")
                    .WithSystemMessage("You are an expert.")
                    .WithAvailableTools("search", "read", "write")
                    .WithExcludedTools("delete")
                    .WithInfiniteSessions()
                    .WithMcpServer("filesystem", "npx", "-y", "@mcp/filesystem", "/workspace")
                    .WithCustomAgent("helper", "You help with tasks.", sub =>
                    {
                        sub.WithDisplayName("Helper")
                           .WithTools("search");
                    })
                    .WithHooks(hooks =>
                    {
                        hooks.OnPreToolUse = async _ => new PreToolUseOutput { PermissionDecision = "allow" };
                        hooks.OnPostToolUse = async _ => new PostToolUseOutput();
                    })
                    .WithUserInputHandler(async req => new UserInputResponse { Answer = "Yes" });
            })
            .Build();

        // Assert
        config.GlobalAutoInvoke.Should().BeTrue();

        var agent = config.Agents[0];
        agent.Name.Should().Be("complete-agent");
        agent.Model.Should().Be("claude-sonnet-4");
        agent.Streaming.Should().BeTrue();
        agent.CanAutoInvoke.Should().BeTrue();
        agent.ReasoningEffort.Should().Be("high");
        agent.SystemMessage.Should().NotBeNull();
        agent.AvailableTools.Should().HaveCount(3);
        agent.ExcludedTools.Should().HaveCount(1);
        agent.InfiniteSessions!.Enabled.Should().BeTrue();
        agent.McpServers.Should().HaveCount(1);
        agent.CustomAgents.Should().HaveCount(1);
        agent.Hooks!.OnPreToolUse.Should().NotBeNull();
        agent.Hooks.OnPostToolUse.Should().NotBeNull();
        agent.OnUserInputRequest.Should().NotBeNull();
    }

    #endregion
}
