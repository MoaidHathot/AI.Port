using FluentAssertions;
using Xunit;

namespace AI.Port.Abstractions.Tests;

public class SubagentEventTests
{
    [Fact]
    public void SubagentSelectedEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new SubagentSelectedEvent
        {
            AgentName = "researcher",
            AgentDisplayName = "Research Agent",
            Tools = new List<string> { "grep", "glob", "view" }
        };

        // Assert
        evt.Type.Should().Be("subagent_selected");
        evt.AgentName.Should().Be("researcher");
        evt.AgentDisplayName.Should().Be("Research Agent");
        evt.Tools.Should().BeEquivalentTo(new[] { "grep", "glob", "view" });
    }

    [Fact]
    public void SubagentStartedEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new SubagentStartedEvent
        {
            ToolCallId = "call_123",
            AgentName = "researcher",
            AgentDisplayName = "Research Agent",
            AgentDescription = "Explores codebases"
        };

        // Assert
        evt.Type.Should().Be("subagent_started");
        evt.ToolCallId.Should().Be("call_123");
        evt.AgentName.Should().Be("researcher");
        evt.AgentDisplayName.Should().Be("Research Agent");
        evt.AgentDescription.Should().Be("Explores codebases");
    }

    [Fact]
    public void SubagentCompletedEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new SubagentCompletedEvent
        {
            ToolCallId = "call_123",
            AgentName = "researcher",
            AgentDisplayName = "Research Agent"
        };

        // Assert
        evt.Type.Should().Be("subagent_completed");
        evt.ToolCallId.Should().Be("call_123");
        evt.AgentName.Should().Be("researcher");
        evt.AgentDisplayName.Should().Be("Research Agent");
    }

    [Fact]
    public void SubagentFailedEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new SubagentFailedEvent
        {
            ToolCallId = "call_123",
            AgentName = "researcher",
            AgentDisplayName = "Research Agent",
            Error = "Agent timeout"
        };

        // Assert
        evt.Type.Should().Be("subagent_failed");
        evt.ToolCallId.Should().Be("call_123");
        evt.AgentName.Should().Be("researcher");
        evt.AgentDisplayName.Should().Be("Research Agent");
        evt.Error.Should().Be("Agent timeout");
    }

    [Fact]
    public void SubagentDeselectedEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new SubagentDeselectedEvent();

        // Assert
        evt.Type.Should().Be("subagent_deselected");
    }

    [Fact]
    public void AllSubagentEvents_ShouldInheritFromSessionEvent()
    {
        // Arrange & Act
        SessionEvent selectedEvent = new SubagentSelectedEvent { AgentName = "test" };
        SessionEvent startedEvent = new SubagentStartedEvent { ToolCallId = "1", AgentName = "test" };
        SessionEvent completedEvent = new SubagentCompletedEvent { ToolCallId = "1", AgentName = "test" };
        SessionEvent failedEvent = new SubagentFailedEvent { ToolCallId = "1", AgentName = "test" };
        SessionEvent deselectedEvent = new SubagentDeselectedEvent();

        // Assert
        selectedEvent.Should().BeAssignableTo<SessionEvent>();
        startedEvent.Should().BeAssignableTo<SessionEvent>();
        completedEvent.Should().BeAssignableTo<SessionEvent>();
        failedEvent.Should().BeAssignableTo<SessionEvent>();
        deselectedEvent.Should().BeAssignableTo<SessionEvent>();
    }

    [Fact]
    public void SubagentEvents_ShouldHaveTimestamp()
    {
        // Arrange
        var beforeCreation = DateTimeOffset.UtcNow;

        // Act
        var evt = new SubagentStartedEvent
        {
            ToolCallId = "call_123",
            AgentName = "researcher"
        };

        var afterCreation = DateTimeOffset.UtcNow;

        // Assert
        evt.Timestamp.Should().BeOnOrAfter(beforeCreation);
        evt.Timestamp.Should().BeOnOrBefore(afterCreation);
    }
}
