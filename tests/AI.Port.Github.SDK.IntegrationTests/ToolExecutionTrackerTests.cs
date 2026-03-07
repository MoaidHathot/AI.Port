using FluentAssertions;
using Xunit;

namespace AI.Port.Github.SDK.IntegrationTests;

/// <summary>
/// Integration tests for <see cref="ToolExecutionTracker"/>.
/// Tests the tracker's ability to correlate tool start and complete events.
/// </summary>
public class ToolExecutionTrackerTests
{
    [Fact]
    public void RecordStart_ShouldTrackExecution()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();

        // Act
        tracker.RecordStart("call-123", "search", new { query = "test" });

        // Assert
        var info = tracker.GetExecutionInfo("call-123");
        info.Should().NotBeNull();
        info!.ToolCallId.Should().Be("call-123");
        info.ToolName.Should().Be("search");
    }

    [Fact]
    public void RecordStart_WithAllParameters_ShouldTrackAllInfo()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        var args = new { query = "test", limit = 10 };

        // Act
        tracker.RecordStart(
            "call-123",
            "mcp-search",
            args,
            mcpServerName: "web-search",
            mcpToolName: "search_web",
            parentToolCallId: "parent-456");

        // Assert
        var info = tracker.GetExecutionInfo("call-123");
        info.Should().NotBeNull();
        info!.ToolName.Should().Be("mcp-search");
        info.McpServerName.Should().Be("web-search");
        info.McpToolName.Should().Be("search_web");
        info.ParentToolCallId.Should().Be("parent-456");
        info.Arguments.Should().BeEquivalentTo(args);
    }

    [Fact]
    public void RecordStart_ShouldSetStartTime()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        var before = DateTimeOffset.UtcNow;

        // Act
        tracker.RecordStart("call-123", "search");

        var after = DateTimeOffset.UtcNow;

        // Assert
        var info = tracker.GetExecutionInfo("call-123");
        info!.StartTime.Should().BeOnOrAfter(before);
        info.StartTime.Should().BeOnOrBefore(after);
    }

    [Fact]
    public void RecordComplete_ShouldReturnExecutionInfo()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        tracker.RecordStart("call-123", "search");

        // Act
        var info = tracker.RecordComplete("call-123", success: true, result: "Search results");

        // Assert
        info.Should().NotBeNull();
        info!.ToolCallId.Should().Be("call-123");
        info.ToolName.Should().Be("search");
        info.Success.Should().BeTrue();
        info.Result.Should().Be("Search results");
    }

    [Fact]
    public void RecordComplete_ShouldRemoveFromTracking()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        tracker.RecordStart("call-123", "search");

        // Act
        tracker.RecordComplete("call-123", success: true);

        // Assert
        var info = tracker.GetExecutionInfo("call-123");
        info.Should().BeNull();
    }

    [Fact]
    public void RecordComplete_WithError_ShouldSetErrorInfo()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        tracker.RecordStart("call-123", "dangerous_tool");

        // Act
        var info = tracker.RecordComplete("call-123", success: false, error: "Permission denied");

        // Assert
        info!.Success.Should().BeFalse();
        info.Error.Should().Be("Permission denied");
        info.Result.Should().BeNull();
    }

    [Fact]
    public void RecordComplete_ShouldSetEndTime()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        tracker.RecordStart("call-123", "search");
        var before = DateTimeOffset.UtcNow;

        // Act
        var info = tracker.RecordComplete("call-123", success: true);

        var after = DateTimeOffset.UtcNow;

        // Assert
        info!.EndTime.Should().NotBeNull();
        info.EndTime!.Value.Should().BeOnOrAfter(before);
        info.EndTime.Value.Should().BeOnOrBefore(after);
    }

    [Fact]
    public void RecordComplete_WithoutStart_ShouldReturnMinimalInfo()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();

        // Act - complete without start
        var info = tracker.RecordComplete("unknown-call", success: true, result: "Some result");

        // Assert
        info.Should().NotBeNull();
        info!.ToolCallId.Should().Be("unknown-call");
        info.ToolName.Should().Be("unknown");
        info.Success.Should().BeTrue();
        info.Result.Should().Be("Some result");
    }

    [Fact]
    public void GetExecutionInfo_NonExistent_ShouldReturnNull()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();

        // Act
        var info = tracker.GetExecutionInfo("non-existent");

        // Assert
        info.Should().BeNull();
    }

    [Fact]
    public void Clear_ShouldRemoveAllExecutions()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        tracker.RecordStart("call-1", "tool1");
        tracker.RecordStart("call-2", "tool2");
        tracker.RecordStart("call-3", "tool3");

        // Act
        tracker.Clear();

        // Assert
        tracker.GetExecutionInfo("call-1").Should().BeNull();
        tracker.GetExecutionInfo("call-2").Should().BeNull();
        tracker.GetExecutionInfo("call-3").Should().BeNull();
    }

    [Fact]
    public void MultipleExecutions_ShouldTrackIndependently()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();

        // Act
        tracker.RecordStart("call-1", "search");
        tracker.RecordStart("call-2", "read");
        tracker.RecordStart("call-3", "write");

        // Assert
        tracker.GetExecutionInfo("call-1")!.ToolName.Should().Be("search");
        tracker.GetExecutionInfo("call-2")!.ToolName.Should().Be("read");
        tracker.GetExecutionInfo("call-3")!.ToolName.Should().Be("write");

        // Complete one
        tracker.RecordComplete("call-2", success: true);

        // Others should still be tracked
        tracker.GetExecutionInfo("call-1").Should().NotBeNull();
        tracker.GetExecutionInfo("call-2").Should().BeNull();
        tracker.GetExecutionInfo("call-3").Should().NotBeNull();
    }

    [Fact]
    public void NestedToolCalls_ShouldTrackParentRelationship()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();

        // Act - parent tool starts
        tracker.RecordStart("parent-call", "orchestrate");

        // Child tools start
        tracker.RecordStart("child-1", "search", parentToolCallId: "parent-call");
        tracker.RecordStart("child-2", "read", parentToolCallId: "parent-call");

        // Assert
        var child1Info = tracker.GetExecutionInfo("child-1");
        var child2Info = tracker.GetExecutionInfo("child-2");

        child1Info!.ParentToolCallId.Should().Be("parent-call");
        child2Info!.ParentToolCallId.Should().Be("parent-call");
    }

    [Fact]
    public void ConcurrentAccess_ShouldBeThreadSafe()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        var tasks = new List<Task>();

        // Act - simulate concurrent access
        for (int i = 0; i < 100; i++)
        {
            var callId = $"call-{i}";
            var toolName = $"tool-{i % 10}";

            tasks.Add(Task.Run(() =>
            {
                tracker.RecordStart(callId, toolName);
                Thread.Sleep(1); // Simulate some work
                tracker.RecordComplete(callId, success: true);
            }));
        }

        Task.WaitAll(tasks.ToArray());

        // Assert - no exceptions and all completed
        // All should be removed after completion
        for (int i = 0; i < 100; i++)
        {
            tracker.GetExecutionInfo($"call-{i}").Should().BeNull();
        }
    }

    [Fact]
    public void ExecutionDuration_CanBeCalculated()
    {
        // Arrange
        var tracker = new ToolExecutionTracker();
        tracker.RecordStart("call-123", "search");

        // Simulate some work
        Thread.Sleep(50);

        // Act
        var info = tracker.RecordComplete("call-123", success: true);

        // Assert
        var duration = info!.EndTime!.Value - info.StartTime;
        duration.Should().BeGreaterThan(TimeSpan.FromMilliseconds(40));
    }
}
