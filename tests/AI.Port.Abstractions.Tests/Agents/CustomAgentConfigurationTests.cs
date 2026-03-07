using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Tools;
using FluentAssertions;
using Xunit;

namespace AI.Port.Abstractions.Tests.Agents;

public class CustomAgentConfigurationTests
{
    [Fact]
    public void CustomAgentConfiguration_ShouldHaveDefaultInferTrue()
    {
        // Arrange & Act
        var config = new CustomAgentConfiguration
        {
            Name = "test-agent",
            Prompt = "Test prompt"
        };

        // Assert
        config.Infer.Should().BeTrue();
    }

    [Fact]
    public void CustomAgentConfiguration_ShouldAllowSettingAllProperties()
    {
        // Arrange
        var mcpServers = new Dictionary<string, McpServerConfiguration>
        {
            ["test-server"] = McpServerConfiguration.Create("test-server", "node", "server.js")
        };
        var tools = new List<string> { "tool1", "tool2" };

        // Act
        var config = new CustomAgentConfiguration
        {
            Name = "test-agent",
            DisplayName = "Test Agent",
            Description = "A test agent",
            Prompt = "You are a test agent.",
            Tools = tools,
            McpServers = mcpServers,
            Infer = false
        };

        // Assert
        config.Name.Should().Be("test-agent");
        config.DisplayName.Should().Be("Test Agent");
        config.Description.Should().Be("A test agent");
        config.Prompt.Should().Be("You are a test agent.");
        config.Tools.Should().BeEquivalentTo(tools);
        config.McpServers.Should().ContainKey("test-server");
        config.Infer.Should().BeFalse();
    }
}
