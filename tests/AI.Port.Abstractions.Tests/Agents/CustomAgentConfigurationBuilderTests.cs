using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Tools;
using FluentAssertions;
using Xunit;

namespace AI.Port.Abstractions.Tests.Agents;

public class CustomAgentConfigurationBuilderTests
{
    [Fact]
    public void Build_WithRequiredProperties_ShouldCreateConfiguration()
    {
        // Arrange
        var builder = new CustomAgentConfigurationBuilder("test-agent", "Test prompt");

        // Act
        var config = builder.Build();

        // Assert
        config.Name.Should().Be("test-agent");
        config.Prompt.Should().Be("Test prompt");
        config.Infer.Should().BeTrue();
    }

    [Fact]
    public void WithDisplayName_ShouldSetDisplayName()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("test-agent", "Test prompt")
            .WithDisplayName("Test Agent")
            .Build();

        // Assert
        config.DisplayName.Should().Be("Test Agent");
    }

    [Fact]
    public void WithDescription_ShouldSetDescription()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("test-agent", "Test prompt")
            .WithDescription("A test agent description")
            .Build();

        // Assert
        config.Description.Should().Be("A test agent description");
    }

    [Fact]
    public void WithTools_ShouldSetTools()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("test-agent", "Test prompt")
            .WithTools("grep", "glob", "view")
            .Build();

        // Assert
        config.Tools.Should().BeEquivalentTo(new[] { "grep", "glob", "view" });
    }

    [Fact]
    public void WithMcpServer_UsingNameAndCommand_ShouldAddMcpServer()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("test-agent", "Test prompt")
            .WithMcpServer("db-server", "node", "db-server.js")
            .Build();

        // Assert
        config.McpServers.Should().ContainKey("db-server");
        config.McpServers!["db-server"].Command.Should().Be("node");
        config.McpServers["db-server"].Arguments.Should().Contain("db-server.js");
    }

    [Fact]
    public void WithMcpServer_UsingConfiguration_ShouldAddMcpServer()
    {
        // Arrange
        var mcpConfig = McpServerConfiguration.Create("fs-server", "npx", "-y", "@modelcontextprotocol/server-filesystem");

        // Act
        var config = new CustomAgentConfigurationBuilder("test-agent", "Test prompt")
            .WithMcpServer(mcpConfig)
            .Build();

        // Assert
        config.McpServers.Should().ContainKey("fs-server");
        config.McpServers!["fs-server"].Command.Should().Be("npx");
    }

    [Fact]
    public void WithMcpServer_UsingBuilder_ShouldAddMcpServerWithConfiguration()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("test-agent", "Test prompt")
            .WithMcpServer("custom-server", "dotnet", builder => builder
                .WithArguments("run", "--project", "Server.csproj")
                .WithEnvironment("DEBUG", "true")
                .WithWorkingDirectory("/app"))
            .Build();

        // Assert
        config.McpServers.Should().ContainKey("custom-server");
        var server = config.McpServers!["custom-server"];
        server.Command.Should().Be("dotnet");
        server.Arguments.Should().BeEquivalentTo(new[] { "run", "--project", "Server.csproj" });
        server.Environment.Should().ContainKey("DEBUG");
        server.WorkingDirectory.Should().Be("/app");
    }

    [Fact]
    public void WithInfer_ShouldSetInferValue()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("test-agent", "Test prompt")
            .WithInfer(false)
            .Build();

        // Assert
        config.Infer.Should().BeFalse();
    }

    [Fact]
    public void WithoutInfer_ShouldSetInferToFalse()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("test-agent", "Test prompt")
            .WithoutInfer()
            .Build();

        // Assert
        config.Infer.Should().BeFalse();
    }

    [Fact]
    public void FluentBuilder_ShouldSupportChainedConfiguration()
    {
        // Arrange & Act
        var config = new CustomAgentConfigurationBuilder("researcher", "You are a research assistant.")
            .WithDisplayName("Research Agent")
            .WithDescription("Explores codebases and answers questions using read-only tools")
            .WithTools("grep", "glob", "view")
            .WithMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem")
            .Build();

        // Assert
        config.Name.Should().Be("researcher");
        config.DisplayName.Should().Be("Research Agent");
        config.Description.Should().Be("Explores codebases and answers questions using read-only tools");
        config.Prompt.Should().Be("You are a research assistant.");
        config.Tools.Should().HaveCount(3);
        config.McpServers.Should().HaveCount(1);
        config.Infer.Should().BeTrue();
    }
}
