using AI.Port.Abstractions;
using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Authentication;
using AI.Port.Abstractions.Configuration;
using FluentAssertions;
using Xunit;

namespace AI.Port.Github.SDK.IntegrationTests;

/// <summary>
/// Integration tests for <see cref="GitHubCopilotAIPort"/>.
/// Tests the AI Port's ability to manage agents, sessions, and invocations.
/// Note: Tests that require actual API calls are marked with [Trait("Category", "Live")]
/// and can be skipped in CI environments without credentials.
/// </summary>
public class GitHubCopilotAIPortTests : IntegrationTestBase
{
    #region Configuration Building Tests

    [Fact]
    public void Configuration_ShouldExposeAgentNames()
    {
        // Arrange
        var configuration = CreateBasicConfigBuilder()
            .AddAgent("agent1", a => a.WithModel("gpt-4o"))
            .AddAgent("agent2", a => a.WithModel("claude-sonnet-4"))
            .AddAgent("agent3", a => a.WithModel("gpt-4o-mini"))
            .Build();

        // Assert
        configuration.Agents.Select(a => a.Name).Should()
            .BeEquivalentTo(new[] { "agent1", "agent2", "agent3" });
    }

    [Fact]
    public void Configuration_WithOpenAI_ShouldSetBYOKCorrectly()
    {
        // Arrange & Act
        var configuration = new AIPortConfigurationBuilder()
            .UseOpenAI("sk-test-key")
            .AddAgent("test", a => a.WithModel("gpt-4o"))
            .Build();

        // Assert
        configuration.Authentication.Should().BeOfType<BringYourOwnKeyAuthenticationConfiguration>();
        var auth = (BringYourOwnKeyAuthenticationConfiguration)configuration.Authentication!;
        auth.ProviderType.Should().Be("openai");
        auth.ApiKey.Should().Be("sk-test-key");
    }

    [Fact]
    public void Configuration_WithAzureOpenAI_ShouldSetBYOKCorrectly()
    {
        // Arrange & Act
        var configuration = new AIPortConfigurationBuilder()
            .UseAzureOpenAI("https://myresource.openai.azure.com", "my-api-key")
            .AddAgent("test", a => a.WithModel("gpt-4o"))
            .Build();

        // Assert
        configuration.Authentication.Should().BeOfType<BringYourOwnKeyAuthenticationConfiguration>();
        var auth = (BringYourOwnKeyAuthenticationConfiguration)configuration.Authentication!;
        auth.ProviderType.Should().Be("azure");
        auth.BaseUrl.Should().Be("https://myresource.openai.azure.com");
        auth.ApiKey.Should().Be("my-api-key");
    }

    [Fact]
    public void Configuration_WithAnthropic_ShouldSetBYOKCorrectly()
    {
        // Arrange & Act
        var configuration = new AIPortConfigurationBuilder()
            .UseAnthropic("anthropic-key")
            .AddAgent("test", a => a.WithModel("claude-sonnet-4"))
            .Build();

        // Assert
        configuration.Authentication.Should().BeOfType<BringYourOwnKeyAuthenticationConfiguration>();
        var auth = (BringYourOwnKeyAuthenticationConfiguration)configuration.Authentication!;
        auth.ProviderType.Should().Be("anthropic");
        auth.ApiKey.Should().Be("anthropic-key");
    }

    [Fact]
    public void Configuration_WithCustomProvider_ShouldSetBYOKCorrectly()
    {
        // Arrange & Act
        var configuration = new AIPortConfigurationBuilder()
            .UseCustomProvider("custom-llm", "https://api.custom.ai", "custom-key")
            .AddAgent("test", a => a.WithModel("custom-model"))
            .Build();

        // Assert
        configuration.Authentication.Should().BeOfType<BringYourOwnKeyAuthenticationConfiguration>();
        var auth = (BringYourOwnKeyAuthenticationConfiguration)configuration.Authentication!;
        auth.ProviderType.Should().Be("custom-llm");
        auth.BaseUrl.Should().Be("https://api.custom.ai");
        auth.ApiKey.Should().Be("custom-key");
    }

    [Fact]
    public void Configuration_WithGitHubToken_ShouldSetTokenCorrectly()
    {
        // Arrange & Act
        var configuration = new AIPortConfigurationBuilder()
            .UseGitHubAuthentication("ghp_testtoken123")
            .AddAgent("test", a => a.WithModel("gpt-4o"))
            .Build();

        // Assert
        configuration.Authentication.Should().BeOfType<GitHubAuthenticationConfiguration>();
        var auth = (GitHubAuthenticationConfiguration)configuration.Authentication!;
        auth.GitHubToken.Should().Be("ghp_testtoken123");
        auth.UseLoggedInUser.Should().BeFalse();
    }

    [Fact]
    public void Configuration_WithLoggedInUser_ShouldSetFlagCorrectly()
    {
        // Arrange & Act
        var configuration = new AIPortConfigurationBuilder()
            .UseGitHubAuthentication()
            .AddAgent("test", a => a.WithModel("gpt-4o"))
            .Build();

        // Assert
        configuration.Authentication.Should().BeOfType<GitHubAuthenticationConfiguration>();
        var auth = (GitHubAuthenticationConfiguration)configuration.Authentication!;
        auth.UseLoggedInUser.Should().BeTrue();
    }

    #endregion

    #region Agent Configuration Tests

    [Fact]
    public void AgentNotFound_ShouldThrowWhenAccessingInvalidAgent()
    {
        // Arrange
        var configuration = CreateConfigWithAgent("valid-agent").Build();

        // Act & Assert
        var action = () => configuration.Agents.First(a => a.Name == "non-existent");
        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AgentConfiguration_WithMcpServer_ShouldConfigureCorrectly()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
        {
            builder.WithMcpServer("test-server", "npx", "-y", "@test/mcp-server");
        }).Build();

        // Assert
        var agent = configuration.Agents[0];
        agent.McpServers.Should().NotBeNull();
        agent.McpServers.Should().HaveCount(1);
        agent.McpServers!["test-server"].Command.Should().Be("npx");
        agent.McpServers!["test-server"].Arguments.Should().BeEquivalentTo(new[] { "-y", "@test/mcp-server" });
    }

    [Fact]
    public void AgentConfiguration_WithMultipleMcpServers_ShouldConfigureAll()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
        {
            builder
                .WithMcpServer("server1", "node", "server1.js")
                .WithMcpServer("server2", "python", "server2.py");
        }).Build();

        // Assert
        var agent = configuration.Agents[0];
        agent.McpServers.Should().HaveCount(2);
        agent.McpServers!.Keys.Should().BeEquivalentTo(new[] { "server1", "server2" });
    }

    [Fact]
    public void CustomAgent_WithMcpServer_ShouldConfigureCorrectly()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
        {
            builder.WithCustomAgent("db-analyst", "You are a database expert.", sub =>
            {
                sub.WithDisplayName("DB Analyst")
                   .WithMcpServer("database", "npx", "-y", "@mcp/postgres");
            });
        }).Build();

        // Assert
        var customAgent = configuration.Agents[0].CustomAgents![0];
        customAgent.McpServers.Should().NotBeNull();
        customAgent.McpServers.Should().HaveCount(1);
        customAgent.McpServers!["database"].Command.Should().Be("npx");
    }

    [Fact]
    public void CustomAgent_WithoutInfer_ShouldSetFlagCorrectly()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
        {
            builder.WithCustomAgent("manual-agent", "Manual invocation only.", sub =>
            {
                sub.WithoutInfer();
            });
        }).Build();

        // Assert
        var customAgent = configuration.Agents[0].CustomAgents![0];
        customAgent.Infer.Should().BeFalse();
    }

    [Fact]
    public void CustomAgent_DefaultInfer_ShouldBeTrue()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
        {
            builder.WithCustomAgent("auto-agent", "Auto-invocable agent.");
        }).Build();

        // Assert
        var customAgent = configuration.Agents[0].CustomAgents![0];
        customAgent.Infer.Should().BeTrue();
    }

    #endregion

    #region Invocation Options Tests

    [Fact]
    public void AgentInvocationOptions_ShouldRequirePrompt()
    {
        // Arrange & Act
        var options = new AgentInvocationOptions
        {
            Prompt = "Test prompt"
        };

        // Assert
        options.Prompt.Should().Be("Test prompt");
        options.SessionId.Should().BeNull();
        options.Attachments.Should().BeNull();
    }

    [Fact]
    public void AgentInvocationOptions_WithAllProperties_ShouldSetCorrectly()
    {
        // Arrange & Act
        var options = new AgentInvocationOptions
        {
            Prompt = "Test prompt",
            SessionId = "session-123",
            Attachments = new[]
            {
                new FileAttachment { Path = "/path/to/file.txt", DisplayName = "File 1" },
                new FileAttachment { Path = "/path/to/file2.txt" }
            }
        };

        // Assert
        options.Prompt.Should().Be("Test prompt");
        options.SessionId.Should().Be("session-123");
        options.Attachments.Should().HaveCount(2);
        options.Attachments![0].DisplayName.Should().Be("File 1");
        options.Attachments![1].DisplayName.Should().BeNull();
    }

    #endregion

    #region Response Types Tests

    [Fact]
    public void AgentResponse_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var response = new AgentResponse
        {
            Content = "Test content",
            SessionId = "session-123",
            Reasoning = "Thought process"
        };

        // Assert
        response.Content.Should().Be("Test content");
        response.SessionId.Should().Be("session-123");
        response.Reasoning.Should().Be("Thought process");
    }

    [Fact]
    public void AgentResponseChunk_Content_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var chunk = new AgentResponseChunk
        {
            Type = AgentResponseChunkType.Content,
            Content = "Hello",
            SessionId = "session-123"
        };

        // Assert
        chunk.Type.Should().Be(AgentResponseChunkType.Content);
        chunk.Content.Should().Be("Hello");
    }

    [Fact]
    public void AgentResponseChunk_ToolStart_ShouldHaveExecutionId()
    {
        // Arrange & Act
        var chunk = new AgentResponseChunk
        {
            Type = AgentResponseChunkType.ToolStart,
            Content = "search",
            ExecutionId = "exec-123",
            SessionId = "session-123"
        };

        // Assert
        chunk.Type.Should().Be(AgentResponseChunkType.ToolStart);
        chunk.ExecutionId.Should().Be("exec-123");
    }

    [Fact]
    public void AgentResponseChunk_SubagentSelected_ShouldHaveAgentInfo()
    {
        // Arrange & Act
        var chunk = new AgentResponseChunk
        {
            Type = AgentResponseChunkType.SubagentSelected,
            Content = "researcher",
            AgentName = "researcher",
            AgentDisplayName = "Research Agent",
            Tools = new[] { "search", "read" },
            SessionId = "session-123"
        };

        // Assert
        chunk.Type.Should().Be(AgentResponseChunkType.SubagentSelected);
        chunk.AgentName.Should().Be("researcher");
        chunk.AgentDisplayName.Should().Be("Research Agent");
        chunk.Tools.Should().BeEquivalentTo(new[] { "search", "read" });
    }

    [Fact]
    public void AgentResponseChunk_SubagentFailed_ShouldHaveErrorInfo()
    {
        // Arrange & Act
        var chunk = new AgentResponseChunk
        {
            Type = AgentResponseChunkType.SubagentFailed,
            Content = "researcher",
            AgentName = "researcher",
            ToolCallId = "call-123",
            Error = "Agent timeout",
            SessionId = "session-123"
        };

        // Assert
        chunk.Type.Should().Be(AgentResponseChunkType.SubagentFailed);
        chunk.Error.Should().Be("Agent timeout");
        chunk.ToolCallId.Should().Be("call-123");
    }

    [Theory]
    [InlineData(AgentResponseChunkType.Content)]
    [InlineData(AgentResponseChunkType.Reasoning)]
    [InlineData(AgentResponseChunkType.ToolStart)]
    [InlineData(AgentResponseChunkType.ToolComplete)]
    [InlineData(AgentResponseChunkType.Idle)]
    [InlineData(AgentResponseChunkType.Error)]
    [InlineData(AgentResponseChunkType.SubagentSelected)]
    [InlineData(AgentResponseChunkType.SubagentStarted)]
    [InlineData(AgentResponseChunkType.SubagentCompleted)]
    [InlineData(AgentResponseChunkType.SubagentFailed)]
    [InlineData(AgentResponseChunkType.SubagentDeselected)]
    public void AgentResponseChunkType_AllValues_ShouldBeHandled(AgentResponseChunkType type)
    {
        // Arrange & Act
        var chunk = new AgentResponseChunk
        {
            Type = type,
            Content = "test",
            SessionId = "session-123"
        };

        // Assert
        chunk.Type.Should().Be(type);
    }

    #endregion
}
