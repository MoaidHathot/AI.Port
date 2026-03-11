using AI.Port.Abstractions.Sessions;
using FluentAssertions;
using Xunit;

namespace AI.Port.Abstractions.Tests.Sessions;

public class SessionModelsTests
{
    #region SessionInfo Tests

    [Fact]
    public void SessionInfo_ShouldSetRequiredProperties()
    {
        // Arrange & Act
        var info = new SessionInfo
        {
            SessionId = "session-123",
            AgentName = "assistant",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        // Assert
        info.SessionId.Should().Be("session-123");
        info.AgentName.Should().Be("assistant");
    }

    [Fact]
    public void SessionInfo_ShouldAllowOptionalProperties()
    {
        // Arrange & Act
        var metadata = new Dictionary<string, object>
        {
            ["key1"] = "value1",
            ["key2"] = 42
        };

        var info = new SessionInfo
        {
            SessionId = "session-123",
            AgentName = "assistant",
            ResourceId = "user-456",
            Title = "My Session",
            Metadata = metadata,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        // Assert
        info.ResourceId.Should().Be("user-456");
        info.Title.Should().Be("My Session");
        info.Metadata.Should().ContainKey("key1");
        info.Metadata!["key2"].Should().Be(42);
    }

    [Fact]
    public void SessionInfo_WithExpression_ShouldCreateModifiedCopy()
    {
        // Arrange
        var original = new SessionInfo
        {
            SessionId = "session-123",
            AgentName = "assistant",
            Title = "Original",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        // Act
        var modified = original with { Title = "Modified" };

        // Assert
        original.Title.Should().Be("Original");
        modified.Title.Should().Be("Modified");
        modified.SessionId.Should().Be(original.SessionId);
    }

    #endregion

    #region SessionListOptions Tests

    [Fact]
    public void SessionListOptions_DefaultValues_ShouldBeNull()
    {
        // Arrange & Act
        var options = new SessionListOptions();

        // Assert
        options.ResourceId.Should().BeNull();
        options.Page.Should().BeNull();
        options.PerPage.Should().BeNull();
    }

    [Fact]
    public void SessionListOptions_ShouldSetProperties()
    {
        // Arrange & Act
        var options = new SessionListOptions
        {
            ResourceId = "user-123",
            Page = 2,
            PerPage = 25
        };

        // Assert
        options.ResourceId.Should().Be("user-123");
        options.Page.Should().Be(2);
        options.PerPage.Should().Be(25);
    }

    #endregion

    #region SessionListResult Tests

    [Fact]
    public void SessionListResult_ShouldSetRequiredProperties()
    {
        // Arrange & Act
        var sessions = new List<SessionInfo>
        {
            new SessionInfo
            {
                SessionId = "s1",
                AgentName = "agent",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            }
        };

        var result = new SessionListResult
        {
            Sessions = sessions,
            HasMore = true,
            TotalCount = 10
        };

        // Assert
        result.Sessions.Should().HaveCount(1);
        result.HasMore.Should().BeTrue();
        result.TotalCount.Should().Be(10);
    }

    #endregion

    #region HistoryOptions Tests

    [Fact]
    public void HistoryOptions_DefaultValues_ShouldBeNull()
    {
        // Arrange & Act
        var options = new HistoryOptions();

        // Assert
        options.Page.Should().BeNull();
        options.PerPage.Should().BeNull();
        options.StartDate.Should().BeNull();
        options.EndDate.Should().BeNull();
        options.Role.Should().BeNull();
    }

    [Fact]
    public void HistoryOptions_ShouldSetAllProperties()
    {
        // Arrange
        var startDate = DateTimeOffset.UtcNow.AddDays(-7);
        var endDate = DateTimeOffset.UtcNow;

        // Act
        var options = new HistoryOptions
        {
            Page = 0,
            PerPage = 50,
            StartDate = startDate,
            EndDate = endDate,
            Role = SessionMessageRole.User
        };

        // Assert
        options.Page.Should().Be(0);
        options.PerPage.Should().Be(50);
        options.StartDate.Should().Be(startDate);
        options.EndDate.Should().Be(endDate);
        options.Role.Should().Be(SessionMessageRole.User);
    }

    #endregion

    #region HistoryResult Tests

    [Fact]
    public void HistoryResult_ShouldSetRequiredProperties()
    {
        // Arrange & Act
        var messages = new List<SessionMessage>
        {
            new SessionMessage
            {
                MessageId = "msg-1",
                Role = SessionMessageRole.User,
                Content = "Hello"
            }
        };

        var result = new HistoryResult
        {
            Messages = messages,
            HasMore = false,
            TotalCount = 1
        };

        // Assert
        result.Messages.Should().HaveCount(1);
        result.HasMore.Should().BeFalse();
        result.TotalCount.Should().Be(1);
    }

    #endregion

    #region SessionCreateOptions Tests

    [Fact]
    public void SessionCreateOptions_DefaultValues_ShouldBeNull()
    {
        // Arrange & Act
        var options = new SessionCreateOptions();

        // Assert
        options.ResourceId.Should().BeNull();
        options.Title.Should().BeNull();
        options.Metadata.Should().BeNull();
    }

    [Fact]
    public void SessionCreateOptions_ShouldSetAllProperties()
    {
        // Arrange & Act
        var metadata = new Dictionary<string, object>
        {
            ["custom"] = "value"
        };

        var options = new SessionCreateOptions
        {
            ResourceId = "user-123",
            Title = "My Session",
            Metadata = metadata
        };

        // Assert
        options.ResourceId.Should().Be("user-123");
        options.Title.Should().Be("My Session");
        options.Metadata.Should().ContainKey("custom");
    }

    #endregion
}
