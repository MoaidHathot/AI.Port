using AI.Port.Abstractions.Search;
using AI.Port.Abstractions.Sessions;
using AI.Port.Abstractions.Storage;
using FluentAssertions;
using Xunit;

namespace AI.Port.Abstractions.Tests.Search;

public class KeywordSearchProviderTests
{
    private readonly InMemorySessionStorage _storage;
    private readonly KeywordSearchProvider _searchProvider;

    public KeywordSearchProviderTests()
    {
        _storage = new InMemorySessionStorage();
        _searchProvider = new KeywordSearchProvider(_storage);
    }

    #region SearchAsync Tests

    [Fact]
    public async Task SearchAsync_ShouldFindMatchingMessages()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "I love machine learning"),
            CreateMessage("msg-2", SessionMessageRole.Assistant, "Machine learning is great!"),
            CreateMessage("msg-3", SessionMessageRole.User, "Tell me about Python")
        });

        // Act
        var results = await _searchProvider.SearchAsync("session-1", "machine learning");

        // Assert
        results.Should().HaveCount(2);
        results.All(m => m.Content.Contains("machine learning", StringComparison.OrdinalIgnoreCase)).Should().BeTrue();
    }

    [Fact]
    public async Task SearchAsync_ShouldBeCaseInsensitive()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "HELLO WORLD"),
            CreateMessage("msg-2", SessionMessageRole.Assistant, "hello there")
        });

        // Act
        var results = await _searchProvider.SearchAsync("session-1", "hello");

        // Assert
        results.Should().HaveCount(2);
    }

    [Fact]
    public async Task SearchAsync_WithMaxResults_ShouldLimitResults()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Python programming"),
            CreateMessage("msg-2", SessionMessageRole.User, "Python is great"),
            CreateMessage("msg-3", SessionMessageRole.User, "I love Python")
        });

        // Act
        var results = await _searchProvider.SearchAsync("session-1", "Python", new SearchOptions
        {
            MaxResults = 2
        });

        // Assert
        results.Should().HaveCount(2);
    }

    [Fact]
    public async Task SearchAsync_WithRoleFilter_ShouldOnlySearchThatRole()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Python question"),
            CreateMessage("msg-2", SessionMessageRole.Assistant, "Python is a programming language"),
            CreateMessage("msg-3", SessionMessageRole.User, "Another Python question")
        });

        // Act
        var results = await _searchProvider.SearchAsync("session-1", "Python", new SearchOptions
        {
            Role = SessionMessageRole.User
        });

        // Assert
        results.Should().HaveCount(2);
        results.All(m => m.Role == SessionMessageRole.User).Should().BeTrue();
    }

    [Fact]
    public async Task SearchAsync_WithNoMatches_ShouldReturnEmpty()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Hello world")
        });

        // Act
        var results = await _searchProvider.SearchAsync("session-1", "nonexistent");

        // Assert
        results.Should().BeEmpty();
    }

    #endregion

    #region SearchAcrossSessionsAsync Tests

    [Fact]
    public async Task SearchAcrossSessionsAsync_ShouldSearchMultipleSessions()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1", "user-1"));
        await _storage.SaveSessionAsync(CreateSessionInfo("session-2", "agent-1", "user-1"));

        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Learning about AI")
        });
        await _storage.SaveMessagesAsync("session-2", new[]
        {
            CreateMessage("msg-2", SessionMessageRole.User, "AI is fascinating")
        });

        // Act
        var results = await _searchProvider.SearchAcrossSessionsAsync("agent-1", "AI", "user-1");

        // Assert
        results.Should().HaveCount(2);
        results.Select(r => r.SessionId).Should().BeEquivalentTo("session-1", "session-2");
    }

    [Fact]
    public async Task SearchAcrossSessionsAsync_ShouldFilterByResourceId()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1", "user-1"));
        await _storage.SaveSessionAsync(CreateSessionInfo("session-2", "agent-1", "user-2"));

        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Hello")
        });
        await _storage.SaveMessagesAsync("session-2", new[]
        {
            CreateMessage("msg-2", SessionMessageRole.User, "Hello")
        });

        // Act
        var results = await _searchProvider.SearchAcrossSessionsAsync("agent-1", "Hello", "user-1");

        // Assert
        results.Should().HaveCount(1);
        results[0].SessionId.Should().Be("session-1");
    }

    [Fact]
    public async Task SearchAcrossSessionsAsync_WithoutResourceId_ShouldSearchAll()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1", "user-1"));
        await _storage.SaveSessionAsync(CreateSessionInfo("session-2", "agent-1", "user-2"));

        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Hello")
        });
        await _storage.SaveMessagesAsync("session-2", new[]
        {
            CreateMessage("msg-2", SessionMessageRole.User, "Hello")
        });

        // Act
        var results = await _searchProvider.SearchAcrossSessionsAsync("agent-1", "Hello");

        // Assert
        results.Should().HaveCount(2);
    }

    [Fact]
    public async Task SearchAcrossSessionsAsync_ShouldIncludeSessionIdInResults()
    {
        // Arrange
        await _storage.SaveSessionAsync(CreateSessionInfo("session-1", "agent-1", "user-1"));
        await _storage.SaveMessagesAsync("session-1", new[]
        {
            CreateMessage("msg-1", SessionMessageRole.User, "Test message")
        });

        // Act
        var results = await _searchProvider.SearchAcrossSessionsAsync("agent-1", "Test", "user-1");

        // Assert
        results.Should().HaveCount(1);
        results[0].SessionId.Should().Be("session-1");
        results[0].Message.Should().NotBeNull();
        results[0].Message.Content.Should().Contain("Test");
    }

    #endregion

    #region Helper Methods

    private static SessionInfo CreateSessionInfo(string sessionId, string agentName, string? resourceId = null)
    {
        return new SessionInfo
        {
            SessionId = sessionId,
            AgentName = agentName,
            ResourceId = resourceId,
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
