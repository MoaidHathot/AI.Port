using AI.Port.Abstractions;
using FluentAssertions;
using Xunit;

namespace AI.Port.Github.SDK.IntegrationTests;

/// <summary>
/// Integration tests for <see cref="IAgentSession"/> and session events.
/// Tests session message types and event handling.
/// </summary>
public class AgentSessionTests : IntegrationTestBase
{
    #region Session Message Tests

    [Fact]
    public void SessionMessage_User_ShouldHaveCorrectRole()
    {
        // Arrange & Act
        var message = new SessionMessage
        {
            MessageId = "msg-001",
            Role = SessionMessageRole.User,
            Content = "Hello, agent!"
        };

        // Assert
        message.Role.Should().Be(SessionMessageRole.User);
        message.Content.Should().Be("Hello, agent!");
        message.MessageId.Should().Be("msg-001");
    }

    [Fact]
    public void SessionMessage_Assistant_ShouldHaveCorrectRole()
    {
        // Arrange & Act
        var message = new SessionMessage
        {
            MessageId = "msg-002",
            Role = SessionMessageRole.Assistant,
            Content = "Hello! How can I help you?"
        };

        // Assert
        message.Role.Should().Be(SessionMessageRole.Assistant);
    }

    [Fact]
    public void SessionMessage_WithTimestamp_ShouldSetCorrectly()
    {
        // Arrange
        var timestamp = DateTimeOffset.UtcNow;

        // Act
        var message = new SessionMessage
        {
            MessageId = "msg-003",
            Role = SessionMessageRole.User,
            Content = "Test",
            Timestamp = timestamp
        };

        // Assert
        message.Timestamp.Should().Be(timestamp);
    }

    [Theory]
    [InlineData(SessionMessageRole.User)]
    [InlineData(SessionMessageRole.Assistant)]
    [InlineData(SessionMessageRole.System)]
    [InlineData(SessionMessageRole.Tool)]
    public void SessionMessageRole_AllValues_ShouldBeValid(SessionMessageRole role)
    {
        // Arrange & Act
        var message = new SessionMessage
        {
            MessageId = $"msg-{role}",
            Role = role,
            Content = "Test content"
        };

        // Assert
        message.Role.Should().Be(role);
    }

    #endregion

    #region Session Event Tests

    [Fact]
    public void AssistantMessageEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new AssistantMessageEvent { Content = "Hello!" };

        // Assert
        evt.Type.Should().Be("assistant_message");
        evt.Content.Should().Be("Hello!");
        evt.Should().BeAssignableTo<SessionEvent>();
    }

    [Fact]
    public void AssistantMessageDeltaEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new AssistantMessageDeltaEvent { DeltaContent = "chunk" };

        // Assert
        evt.Type.Should().Be("assistant_message_delta");
        evt.DeltaContent.Should().Be("chunk");
    }

    [Fact]
    public void AssistantReasoningEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new AssistantReasoningEvent { Content = "Let me think..." };

        // Assert
        evt.Type.Should().Be("assistant_reasoning");
        evt.Content.Should().Be("Let me think...");
    }

    [Fact]
    public void AssistantReasoningDeltaEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new AssistantReasoningDeltaEvent { DeltaContent = "thinking..." };

        // Assert
        evt.Type.Should().Be("assistant_reasoning_delta");
        evt.DeltaContent.Should().Be("thinking...");
    }

    [Fact]
    public void ToolExecutionStartEvent_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var evt = new ToolExecutionStartEvent
        {
            ExecutionId = "exec-123",
            ToolName = "search",
            Arguments = new { query = "test" },
            McpServerName = "web-search",
            McpToolName = "search_web",
            ParentExecutionId = "parent-123"
        };

        // Assert
        evt.Type.Should().Be("tool_execution_start");
        evt.ExecutionId.Should().Be("exec-123");
        evt.ToolName.Should().Be("search");
        evt.McpServerName.Should().Be("web-search");
        evt.McpToolName.Should().Be("search_web");
        evt.ParentExecutionId.Should().Be("parent-123");
    }

    [Fact]
    public void ToolExecutionCompleteEvent_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var evt = new ToolExecutionCompleteEvent
        {
            ExecutionId = "exec-123",
            ToolName = "search",
            Success = true,
            Result = "Search results",
            ParentExecutionId = "parent-123"
        };

        // Assert
        evt.Type.Should().Be("tool_execution_complete");
        evt.ExecutionId.Should().Be("exec-123");
        evt.ToolName.Should().Be("search");
        evt.Success.Should().BeTrue();
        evt.Result.Should().Be("Search results");
        evt.Error.Should().BeNull();
    }

    [Fact]
    public void ToolExecutionCompleteEvent_WithError_ShouldHaveErrorInfo()
    {
        // Arrange & Act
        var evt = new ToolExecutionCompleteEvent
        {
            ExecutionId = "exec-123",
            ToolName = "dangerous_tool",
            Success = false,
            Error = "Permission denied"
        };

        // Assert
        evt.Success.Should().BeFalse();
        evt.Error.Should().Be("Permission denied");
        evt.Result.Should().BeNull();
    }

    [Fact]
    public void SessionIdleEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new SessionIdleEvent();

        // Assert
        evt.Type.Should().Be("session_idle");
    }

    [Fact]
    public void SessionErrorEvent_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var evt = new SessionErrorEvent { Message = "Connection lost" };

        // Assert
        evt.Type.Should().Be("session_error");
        evt.Message.Should().Be("Connection lost");
    }

    [Fact]
    public void SessionCompactionStartEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new SessionCompactionStartEvent();

        // Assert
        evt.Type.Should().Be("session_compaction_start");
    }

    [Fact]
    public void SessionCompactionCompleteEvent_ShouldHaveTokenCounts()
    {
        // Arrange & Act
        var evt = new SessionCompactionCompleteEvent
        {
            TokensBefore = 10000,
            TokensAfter = 3000
        };

        // Assert
        evt.Type.Should().Be("session_compaction_complete");
        evt.TokensBefore.Should().Be(10000);
        evt.TokensAfter.Should().Be(3000);
    }

    [Fact]
    public void UserMessageEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new UserMessageEvent { Content = "User input" };

        // Assert
        evt.Type.Should().Be("user_message");
        evt.Content.Should().Be("User input");
    }

    [Fact]
    public void SessionStartEvent_ShouldHaveSource()
    {
        // Arrange & Act
        var evt = new SessionStartEvent { Source = "new" };

        // Assert
        evt.Type.Should().Be("session_start");
        evt.Source.Should().Be("new");
    }

    [Fact]
    public void AllSessionEvents_ShouldHaveTimestamp()
    {
        // Arrange
        var before = DateTimeOffset.UtcNow;

        // Act
        var events = new SessionEvent[]
        {
            new AssistantMessageEvent { Content = "test" },
            new AssistantMessageDeltaEvent { DeltaContent = "test" },
            new AssistantReasoningEvent { Content = "test" },
            new ToolExecutionStartEvent { ExecutionId = "1", ToolName = "test" },
            new ToolExecutionCompleteEvent { ExecutionId = "1", ToolName = "test" },
            new SessionIdleEvent(),
            new SessionErrorEvent { Message = "test" },
            new SessionCompactionStartEvent(),
            new SessionCompactionCompleteEvent(),
            new UserMessageEvent { Content = "test" },
            new SessionStartEvent(),
            new SubagentSelectedEvent { AgentName = "test" },
            new SubagentStartedEvent { ToolCallId = "1", AgentName = "test" },
            new SubagentCompletedEvent { ToolCallId = "1", AgentName = "test" },
            new SubagentFailedEvent { ToolCallId = "1", AgentName = "test" },
            new SubagentDeselectedEvent()
        };

        var after = DateTimeOffset.UtcNow;

        // Assert
        foreach (var evt in events)
        {
            evt.Timestamp.Should().BeOnOrAfter(before);
            evt.Timestamp.Should().BeOnOrBefore(after);
        }
    }

    #endregion

    #region Subagent Event Tests

    [Fact]
    public void SubagentSelectedEvent_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var evt = new SubagentSelectedEvent
        {
            AgentName = "researcher",
            AgentDisplayName = "Research Agent",
            Tools = new List<string> { "search", "read" }
        };

        // Assert
        evt.Type.Should().Be("subagent_selected");
        evt.AgentName.Should().Be("researcher");
        evt.AgentDisplayName.Should().Be("Research Agent");
        evt.Tools.Should().BeEquivalentTo(new[] { "search", "read" });
    }

    [Fact]
    public void SubagentStartedEvent_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var evt = new SubagentStartedEvent
        {
            ToolCallId = "call-123",
            AgentName = "editor",
            AgentDisplayName = "Editor Agent",
            AgentDescription = "Makes code changes"
        };

        // Assert
        evt.Type.Should().Be("subagent_started");
        evt.ToolCallId.Should().Be("call-123");
        evt.AgentName.Should().Be("editor");
        evt.AgentDisplayName.Should().Be("Editor Agent");
        evt.AgentDescription.Should().Be("Makes code changes");
    }

    [Fact]
    public void SubagentCompletedEvent_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var evt = new SubagentCompletedEvent
        {
            ToolCallId = "call-123",
            AgentName = "editor",
            AgentDisplayName = "Editor Agent"
        };

        // Assert
        evt.Type.Should().Be("subagent_completed");
        evt.ToolCallId.Should().Be("call-123");
        evt.AgentName.Should().Be("editor");
    }

    [Fact]
    public void SubagentFailedEvent_ShouldHaveErrorInfo()
    {
        // Arrange & Act
        var evt = new SubagentFailedEvent
        {
            ToolCallId = "call-123",
            AgentName = "editor",
            AgentDisplayName = "Editor Agent",
            Error = "Tool execution failed"
        };

        // Assert
        evt.Type.Should().Be("subagent_failed");
        evt.Error.Should().Be("Tool execution failed");
    }

    [Fact]
    public void SubagentDeselectedEvent_ShouldHaveCorrectType()
    {
        // Arrange & Act
        var evt = new SubagentDeselectedEvent();

        // Assert
        evt.Type.Should().Be("subagent_deselected");
    }

    #endregion
}
