using AI.Port.Abstractions.Sessions;
using AI.Port.Abstractions.Storage;
using FluentAssertions;
using Xunit;

namespace AI.Port.Abstractions.Tests.Storage;

public class InMemorySessionStorageTests
{
    private readonly InMemorySessionStorage _storage = new();

    #region SaveSessionAsync Tests

    [Fact]
    public async Task SaveSessionAsync_ShouldStoreSession()
    {
        // Arrange
        var sessionInfo = CreateSessionInfo("session-1", "agent-1");

        // Act
        await _storage.SaveSessionAsync(sessionInfo);
        var retrieved = await _storage.GetSessionAsync("session-1");

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.SessionId.Should().Be("session-1");
        retrieved.AgentName.Should().Be("agent-1");
    }

    [Fact]
    public async Task SaveSessionAsync_ShouldUpdateExistingSession()
    {
        // Arrange
        var sessionInfo = CreateSessionInfo("session-1", "agent-1", title: "Original");
        await _storage.SaveSessionAsync(sessionInfo);

        var updated = sessionInfo with { Title = "Updated", UpdatedAt = DateTimeOffset.UtcNow };

        // Act
        await _storage.SaveSessionAsync(updated);
        var retrieved = await _storage.GetSessionAsync("session-1");

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Title.Should().Be("Updated");
    }

    #endregion

    #region GetSessionAsync Tests

    [Fact]
    public async Task GetSessionAsync_WithNonExistentId_ShouldReturnNull()
    {
        // Act
        var result = await _storage.GetSessionAsync("non-existent");

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region DeleteSessionAsync Tests

    [Fact]
    public async Task DeleteSessionAsync_ShouldRemoveSession()
    {
        // Arrange
        var sessionInfo = CreateSessionInfo("session-1", "agent-1");
        await _storage.SaveSessionAsync(sessionInfo);

        // Act
        await _storage.DeleteSessionAsync("session-1");
        var retrieved = await _storage.GetSessionAsync("session-1");

        // Assert
        retrieved.Should().BeNull();
    }

    [Fact]
    public async Task DeleteSessionAsync_WithNonExistentId_ShouldNotThrow()
    {
        // Act
        var act = async () => await _storage.DeleteSessionAsync("non-existent");

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteSessionAsync_ShouldAlsoDeleteMessages()
    {
        // Arrange
        var sessionInfo = CreateSessionInfo("session-1", "agent-1");
        await _storage.SaveSessionAsync(sessionInfo);
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Hello")
        });

        // Act
        await _storage.DeleteSessionAsync("session-1");
        var messages = await _storage.GetMessagesAsync("session-1");

        // Assert
        messages.Messages.Should().BeEmpty();
    }

    #endregion

    #region ListSessionsAsync Tests

    [Fact]
    public async Task ListSessionsAsync_ShouldReturnAllSessionsForAgent()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveSessionAsync(CreateSessionInfo("session-2", "agent-1"));
        await _storage.SaveSessionAsync(CreateSessionInfo("session-3", "agent-2"));

        // Act
        var result = await _storage.ListSessionsAsync("agent-1");

        // Assert
        result.Sessions.Should().HaveCount(2);
        result.Sessions.Select(s => s.SessionId).Should().BeEquivalentTo("session-1", "session-2");
    }

    [Fact]
    public async Task ListSessionsAsync_WithResourceId_ShouldFilterByResource()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1", resourceId: "user-1"));
        await _storage.SaveSessionAsync(CreateSessionInfo("session-2", "agent-1", resourceId: "user-1"));
        await _storage.SaveSessionAsync(CreateSessionInfo("session-3", "agent-1", resourceId: "user-2"));

        // Act
        var result = await _storage.ListSessionsAsync("agent-1", new SessionListOptions { ResourceId = "user-1" });

        // Assert
        result.Sessions.Should().HaveCount(2);
        result.Sessions.All(s => s.ResourceId == "user-1").Should().BeTrue();
    }

    [Fact]
    public async Task ListSessionsAsync_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange
        for (int i = 0; i < 10; i++)
        {
            await _storage.SaveSessionAsync(CreateSessionInfo($"session-{i}", "agent-1"));
        }

        // Act
        var result = await _storage.ListSessionsAsync("agent-1", new SessionListOptions
        {
            Page = 1,
            PerPage = 3
        });

        // Assert
        result.Sessions.Should().HaveCount(3);
        result.HasMore.Should().BeTrue();
        result.TotalCount.Should().Be(10);
    }

    [Fact]
    public async Task ListSessionsAsync_LastPage_ShouldHaveNoMore()
    {
        // Arrange
        for (int i = 0; i < 5; i++)
        {
            await _storage.SaveSessionAsync(CreateSessionInfo($"session-{i}", "agent-1"));
        }

        // Act
        var result = await _storage.ListSessionsAsync("agent-1", new SessionListOptions
        {
            Page = 1,
            PerPage = 3
        });

        // Assert
        result.Sessions.Should().HaveCount(2);
        result.HasMore.Should().BeFalse();
    }

    [Fact]
    public async Task ListSessionsAsync_WithNoSessions_ShouldReturnEmptyResult()
    {
        // Act
        var result = await _storage.ListSessionsAsync("agent-1");

        // Assert
        result.Sessions.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.HasMore.Should().BeFalse();
    }

    #endregion

    #region SaveMessagesAsync Tests

    [Fact]
    public async Task SaveMessagesAsync_ShouldStoreMessages()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        var messages = new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Hello"),
            CreateMessage("msg-2", SessionMessageRole.Assistant, "Hi there!")
        };

        // Act
        await _storage.SaveMessagesAsync("session-1", messages);
        var result = await _storage.GetMessagesAsync("session-1");

        // Assert
        result.Messages.Should().HaveCount(2);
        result.Messages[0].MessageId.Should().Be("msg-1");
        result.Messages[1].MessageId.Should().Be("msg-2");
    }

    [Fact]
    public async Task SaveMessagesAsync_ShouldAppendToExisting()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "First")
        });

        // Act
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-2", SessionMessageRole.Assistant, "Second")
        });

        var result = await _storage.GetMessagesAsync("session-1");

        // Assert
        result.Messages.Should().HaveCount(2);
    }

    [Fact]
    public async Task SaveMessagesAsync_WithoutSession_ShouldThrow()
    {
        // Arrange
        var messages = new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Hello")
        };

        // Act
        var act = async () => await _storage.SaveMessagesAsync("non-existent", messages);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Session*not found*");
    }

    #endregion

    #region GetMessagesAsync Tests

    [Fact]
    public async Task GetMessagesAsync_WithNoMessages_ShouldReturnEmptyResult()
    {
        // Act
        var result = await _storage.GetMessagesAsync("non-existent");

        // Assert
        result.Messages.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task GetMessagesAsync_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        var messages = Enumerable.Range(0, 10)
            .Select(i => CreateMessage($"msg-{i}", SessionMessageRole.User, $"Message {i}"))
            .ToList();
        await _storage.SaveMessagesAsync("session-1", messages);

        // Act
        var result = await _storage.GetMessagesAsync("session-1", new HistoryOptions
        {
            Page = 0,
            PerPage = 3
        });

        // Assert
        result.Messages.Should().HaveCount(3);
        result.HasMore.Should().BeTrue();
        result.TotalCount.Should().Be(10);
    }

    [Fact]
    public async Task GetMessagesAsync_WithRoleFilter_ShouldFilterByRole()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "User message 1"),
            CreateMessage("msg-2", SessionMessageRole.Assistant, "Assistant message"),
            CreateMessage("msg-3", SessionMessageRole.User, "User message 2")
        });

        // Act
        var result = await _storage.GetMessagesAsync("session-1", new HistoryOptions
        {
            Role = SessionMessageRole.User
        });

        // Assert
        result.Messages.Should().HaveCount(2);
        result.Messages.All(m => m.Role == SessionMessageRole.User).Should().BeTrue();
    }

    #endregion

    #region GetMessageAsync Tests

    [Fact]
    public async Task GetMessageAsync_ShouldReturnMessage()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Hello")
        });

        // Act
        var message = await _storage.GetMessageAsync("session-1", "msg-1");

        // Assert
        message.Should().NotBeNull();
        message!.MessageId.Should().Be("msg-1");
        message.Content.Should().Be("Hello");
    }

    [Fact]
    public async Task GetMessageAsync_WithNonExistentId_ShouldReturnNull()
    {
        // Act
        var message = await _storage.GetMessageAsync("session-1", "non-existent");

        // Assert
        message.Should().BeNull();
    }

    #endregion

    #region UpdateSessionStatsAsync Tests

    [Fact]
    public async Task UpdateSessionStatsAsync_ShouldUpdateTimestamp()
    {
        // Arrange
        var originalTime = DateTimeOffset.UtcNow.AddMinutes(-5);
        var session = CreateSessionInfo("session-1", "agent-1") with { UpdatedAt = originalTime };
        await _storage.SaveSessionAsync(session);

        // Act
        await _storage.UpdateSessionStatsAsync("session-1", 5);
        var updated = await _storage.GetSessionAsync("session-1");

        // Assert
        updated.Should().NotBeNull();
        updated!.UpdatedAt.Should().BeAfter(originalTime);
    }

    #endregion

    #region Helper Methods

    private static SessionInfo CreateSessionInfo(
        string sessionId,
        string agentName,
        string? resourceId = null,
        string? title = null)
    {
        return new SessionInfo
        {
            SessionId = sessionId,
            AgentName = agentName,
            ResourceId = resourceId,
            Title = title,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    private static SessionMessage CreateMessage(string messageId, SessionMessageRole role, string content)
    {
        return new SessionMessage
        {
            MessageId = messageId,
            Role = role,
            Content = content,
            Timestamp = DateTimeOffset.UtcNow
        };
    }

    #endregion
}
