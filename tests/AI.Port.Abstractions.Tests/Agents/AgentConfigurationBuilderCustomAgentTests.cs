using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Tools;
using FluentAssertions;
using Xunit;

namespace AI.Port.Abstractions.Tests.Agents;

public class AgentConfigurationBuilderCustomAgentTests
{
    [Fact]
    public void WithCustomAgent_UsingNameAndPrompt_ShouldAddCustomAgent()
    {
        // Arrange
        var builder = new AgentConfigurationBuilder("main-agent");

        // Act
        var config = builder
            .WithCustomAgent("sub-agent", "You are a sub-agent.")
            .Build();

        // Assert
        config.CustomAgents.Should().HaveCount(1);
        config.CustomAgents![0].Name.Should().Be("sub-agent");
        config.CustomAgents[0].Prompt.Should().Be("You are a sub-agent.");
    }

    [Fact]
    public void WithCustomAgent_UsingConfigureAction_ShouldConfigureCustomAgent()
    {
        // Arrange
        var builder = new AgentConfigurationBuilder("main-agent");

        // Act
        var config = builder
            .WithCustomAgent("researcher", "You are a research assistant.", agent => agent
                .WithDisplayName("Research Agent")
                .WithDescription("Explores codebases")
                .WithTools("grep", "glob", "view"))
            .Build();

        // Assert
        config.CustomAgents.Should().HaveCount(1);
        var agent = config.CustomAgents![0];
        agent.Name.Should().Be("researcher");
        agent.DisplayName.Should().Be("Research Agent");
        agent.Description.Should().Be("Explores codebases");
        agent.Tools.Should().BeEquivalentTo(new[] { "grep", "glob", "view" });
    }

    [Fact]
    public void WithCustomAgent_UsingConfiguration_ShouldAddConfiguration()
    {
        // Arrange
        var customAgent = new CustomAgentConfiguration
        {
            Name = "editor",
            Prompt = "You are a code editor.",
            DisplayName = "Editor Agent",
            Infer = false
        };

        // Act
        var config = new AgentConfigurationBuilder("main-agent")
            .WithCustomAgent(customAgent)
            .Build();

        // Assert
        config.CustomAgents.Should().HaveCount(1);
        config.CustomAgents![0].Should().Be(customAgent);
    }

    [Fact]
    public void WithCustomAgent_Multiple_ShouldAddAllCustomAgents()
    {
        // Arrange & Act
        var config = new AgentConfigurationBuilder("main-agent")
            .WithCustomAgent("researcher", "Research prompt")
            .WithCustomAgent("editor", "Editor prompt")
            .WithCustomAgent("reviewer", "Reviewer prompt")
            .Build();

        // Assert
        config.CustomAgents.Should().HaveCount(3);
        config.CustomAgents!.Select(a => a.Name).Should().BeEquivalentTo(new[] { "researcher", "editor", "reviewer" });
    }

    [Fact]
    public void WithMcpServer_OnAgent_ShouldAddMcpServer()
    {
        // Arrange & Act
        var config = new AgentConfigurationBuilder("main-agent")
            .WithMcpServer("database", "node", builder => builder
                .WithArguments("db-server.js")
                .WithEnvironment("DB_HOST", "localhost"))
            .Build();

        // Assert
        config.McpServers.Should().ContainKey("database");
        config.McpServers!["database"].Command.Should().Be("node");
    }

    [Fact]
    public void WithMcpServer_UsingConfiguration_ShouldAddMcpServer()
    {
        // Arrange
        var mcpConfig = McpServerConfiguration.Create("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem");

        // Act
        var config = new AgentConfigurationBuilder("main-agent")
            .WithMcpServer(mcpConfig)
            .Build();

        // Assert
        config.McpServers.Should().ContainKey("filesystem");
    }

    [Fact]
    public void CombinedConfiguration_ShouldSupportBothCustomAgentsAndMcpServers()
    {
        // Arrange & Act
        var config = new AgentConfigurationBuilder("main-agent")
            .WithModel("gpt-4.1")
            .WithMcpServer("database", "node", builder => builder
                .WithArguments("db-server.js"))
            .WithCustomAgent("db-analyst", "You are a database expert.", agent => agent
                .WithDescription("Analyzes database schemas")
                .WithMcpServer("database", "node", "db-server.js"))
            .Build();

        // Assert
        config.McpServers.Should().ContainKey("database");
        config.CustomAgents.Should().HaveCount(1);
        config.CustomAgents![0].Name.Should().Be("db-analyst");
        config.CustomAgents[0].McpServers.Should().ContainKey("database");
    }
}
