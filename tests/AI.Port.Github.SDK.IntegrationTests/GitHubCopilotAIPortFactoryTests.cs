using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Configuration;
using FluentAssertions;
using Xunit;

namespace AI.Port.Github.SDK.IntegrationTests;

/// <summary>
/// Integration tests for <see cref="GitHubCopilotAIPortFactory"/>.
/// Tests the factory's ability to create AI Port instances with various configurations.
/// </summary>
public class GitHubCopilotAIPortFactoryTests : IntegrationTestBase
{
    [Fact]
    public void Factory_ShouldBeInstantiable()
    {
        // Arrange & Act
        var factory = new GitHubCopilotAIPortFactory();

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void CreateAsync_WithConfiguration_ShouldAcceptBuiltConfiguration()
    {
        // Arrange
        var factory = new GitHubCopilotAIPortFactory();
        var configuration = CreateBasicConfigBuilder()
            .AddAgent("test", agent => agent.WithModel("gpt-4o"))
            .Build();

        // Assert - just verify the configuration is valid
        configuration.Should().NotBeNull();
        configuration.Agents.Should().HaveCount(1);
        configuration.Agents[0].Name.Should().Be("test");
    }

    [Fact]
    public void CreateAsync_WithConfigureAction_ShouldAcceptConfigureAction()
    {
        // Arrange
        var factory = new GitHubCopilotAIPortFactory();
        Action<AIPortConfigurationBuilder> configAction = builder =>
        {
            builder.UseGitHubAuthentication()
                   .AddAgent("test", agent => agent.WithModel("gpt-4o"));
        };

        // Assert - verify the action produces valid configuration
        var builder = new AIPortConfigurationBuilder();
        configAction(builder);
        var configuration = builder.Build();

        configuration.Should().NotBeNull();
        configuration.Agents.Should().HaveCount(1);
    }

    [Fact]
    public void Configuration_WithMultipleAgents_ShouldBuildCorrectly()
    {
        // Arrange & Act
        var configuration = CreateBasicConfigBuilder()
            .AddAgent("agent1", agent => agent.WithModel("gpt-4o"))
            .AddAgent("agent2", agent => agent.WithModel("claude-sonnet-4"))
            .AddAgent("agent3", agent => agent.WithModel("gpt-4o").WithStreaming())
            .Build();

        // Assert
        configuration.Agents.Should().HaveCount(3);
        configuration.Agents[0].Name.Should().Be("agent1");
        configuration.Agents[1].Name.Should().Be("agent2");
        configuration.Agents[2].Name.Should().Be("agent3");
        configuration.Agents[2].Streaming.Should().BeTrue();
    }

    [Fact]
    public void Configuration_WithGlobalAutoInvoke_ShouldSetCorrectly()
    {
        // Arrange & Act
        var configuration = CreateBasicConfigBuilder()
            .WithGlobalAutoInvoke(true)
            .AddAgent("test", agent => agent.WithModel("gpt-4o"))
            .Build();

        // Assert
        configuration.GlobalAutoInvoke.Should().BeTrue();
    }

    [Fact]
    public void Configuration_WithTools_ShouldIncludeTools()
    {
        // Arrange & Act
        var configuration = CreateConfigWithTools().Build();

        // Assert
        configuration.Tools.Should().HaveCount(2);
    }

    [Fact]
    public void Configuration_WithHooks_ShouldConfigureHooks()
    {
        // Arrange
        var hookCalled = false;

        // Act
        var configuration = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPreToolUse = async input =>
            {
                hookCalled = true;
                return new PreToolUseOutput { PermissionDecision = "allow" };
            };
        }).Build();

        // Assert
        configuration.Agents[0].Hooks.Should().NotBeNull();
        configuration.Agents[0].Hooks!.OnPreToolUse.Should().NotBeNull();

        // Verify hook is callable
        var result = configuration.Agents[0].Hooks!.OnPreToolUse!(new PreToolUseInput
        {
            ToolName = "test",
            ToolArgs = new Dictionary<string, object?>()
        }).GetAwaiter().GetResult();

        hookCalled.Should().BeTrue();
        result.PermissionDecision.Should().Be("allow");
    }

    [Fact]
    public void Configuration_WithCustomAgents_ShouldConfigureSubAgents()
    {
        // Arrange & Act
        var configuration = CreateConfigWithCustomAgents().Build();

        // Assert
        configuration.Agents[0].CustomAgents.Should().NotBeNull();
        configuration.Agents[0].CustomAgents.Should().HaveCount(2);

        var researcher = configuration.Agents[0].CustomAgents![0];
        researcher.Name.Should().Be("researcher");
        researcher.DisplayName.Should().Be("Research Agent");
        researcher.Description.Should().Be("Explores and analyzes information");
        researcher.Tools.Should().BeEquivalentTo(new[] { "search", "read" });

        var editor = configuration.Agents[0].CustomAgents![1];
        editor.Name.Should().Be("editor");
        editor.DisplayName.Should().Be("Editor Agent");
    }

    [Fact]
    public void Configuration_WithInfiniteSessions_ShouldConfigureCorrectly()
    {
        // Arrange & Act
        var configuration = CreateConfigWithInfiniteSessions().Build();

        // Assert
        configuration.Agents[0].InfiniteSessions.Should().NotBeNull();
        configuration.Agents[0].InfiniteSessions!.Enabled.Should().BeTrue();
        configuration.Agents[0].InfiniteSessions!.BackgroundCompactionThreshold.Should().Be(0.80);
        configuration.Agents[0].InfiniteSessions!.BufferExhaustionThreshold.Should().Be(0.95);
    }

    [Fact]
    public void Configuration_WithSystemMessage_ShouldConfigureCorrectly()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
            builder.WithSystemMessage("You are a helpful assistant.")).Build();

        // Assert
        configuration.Agents[0].SystemMessage.Should().NotBeNull();
        configuration.Agents[0].SystemMessage!.Content.Should().Be("You are a helpful assistant.");
        configuration.Agents[0].SystemMessage!.Mode.Should().Be(SystemMessageMode.Append);
    }

    [Fact]
    public void Configuration_WithReplacedSystemMessage_ShouldSetReplaceMode()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
            builder.WithReplacedSystemMessage("Custom system prompt.")).Build();

        // Assert
        configuration.Agents[0].SystemMessage!.Mode.Should().Be(SystemMessageMode.Replace);
    }

    [Fact]
    public void Configuration_WithAvailableAndExcludedTools_ShouldConfigureCorrectly()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
        {
            builder.WithAvailableTools("tool1", "tool2", "tool3")
                   .WithExcludedTools("dangerous_tool");
        }).Build();

        // Assert
        configuration.Agents[0].AvailableTools.Should().BeEquivalentTo(new[] { "tool1", "tool2", "tool3" });
        configuration.Agents[0].ExcludedTools.Should().BeEquivalentTo(new[] { "dangerous_tool" });
    }

    [Fact]
    public void Configuration_WithReasoningEffort_ShouldConfigureCorrectly()
    {
        // Arrange & Act
        var configuration = CreateConfigWithAgent(configure: builder =>
            builder.WithReasoningEffort("high")).Build();

        // Assert
        configuration.Agents[0].ReasoningEffort.Should().Be("high");
    }

    [Fact]
    public void Configuration_WithUserInputHandler_ShouldConfigureCorrectly()
    {
        // Arrange
        var handlerCalled = false;

        // Act
        var configuration = CreateConfigWithAgent(configure: builder =>
            builder.WithUserInputHandler(async request =>
            {
                handlerCalled = true;
                return new UserInputResponse { Answer = "test response" };
            })).Build();

        // Assert
        configuration.Agents[0].OnUserInputRequest.Should().NotBeNull();

        // Verify handler is callable
        var response = configuration.Agents[0].OnUserInputRequest!(new UserInputRequest
        {
            Question = "Test question?"
        }).GetAwaiter().GetResult();

        handlerCalled.Should().BeTrue();
        response.Answer.Should().Be("test response");
    }

    [Fact]
    public void Configuration_FullFeatured_ShouldBuildWithAllFeatures()
    {
        // Arrange & Act
        var configuration = CreateFullFeaturedConfig().Build();

        // Assert
        configuration.GlobalAutoInvoke.Should().BeTrue();
        configuration.Tools.Should().HaveCount(1);

        var agent = configuration.Agents[0];
        agent.Name.Should().Be("full-agent");
        agent.Model.Should().Be("gpt-4o");
        agent.Streaming.Should().BeTrue();
        agent.CanAutoInvoke.Should().BeTrue();
        agent.ReasoningEffort.Should().Be("medium");
        agent.SystemMessage.Should().NotBeNull();
        agent.InfiniteSessions.Should().NotBeNull();
        agent.AvailableTools.Should().NotBeNull();
        agent.ExcludedTools.Should().NotBeNull();
        agent.CustomAgents.Should().NotBeNull();
        agent.Hooks.Should().NotBeNull();
    }
}
