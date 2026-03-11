// Session Management Sample
// Demonstrates session persistence, history, metadata, search, and multi-turn conversations

using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Abstractions.Sessions;
using AI.Port.Abstractions.Search;
using AI.Port.Github.SDK;

Console.WriteLine("=== AI.Port Session Management Sample ===");
Console.WriteLine();

// Configure with JSON file storage for persistence across runs
var storagePath = Path.Combine(Path.GetTempPath(), "aiport-sessions");
Directory.CreateDirectory(storagePath);
Console.WriteLine($"Using storage path: {storagePath}");
Console.WriteLine();

var factory = new GitHubCopilotAIPortFactory();

await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()
    // Use JSON file storage for session persistence
    .WithJsonFileSessionStorage(storagePath)
    .AddAgent("assistant", agent => agent
        .WithModel("claude-opus-4.6")
        .WithStreaming()
        .WithSystemMessage("You are a helpful assistant. Remember context from our conversation.")
        .WithInfiniteSessions(
            enabled: true,
            backgroundThreshold: 0.80,
            exhaustionThreshold: 0.95
        )
    )
);

Console.WriteLine("AI Port created with session support!");
Console.WriteLine();

// Demo 1: Session creation with options (ResourceId, Title, Metadata)
Console.WriteLine("=== Demo 1: Session with Metadata ===");
Console.WriteLine("Creating a session with title, resource ID, and custom metadata.");
Console.WriteLine(new string('-', 60));

var session = await port.GetSessionAsync("assistant", new SessionCreateOptions
{
    ResourceId = "user-123",
    Title = "Machine Learning Discussion",
    Metadata = new Dictionary<string, object>
    {
        ["topic"] = "ML",
        ["priority"] = "high",
        ["tags"] = new[] { "education", "ai" }
    }
});

Console.WriteLine($"Session ID: {session.SessionId}");
Console.WriteLine($"Title: {session.Title}");
Console.WriteLine($"Resource ID: {session.ResourceId}");
Console.WriteLine($"Created: {session.CreatedAt:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"Metadata: {string.Join(", ", session.Metadata?.Select(kv => $"{kv.Key}={kv.Value}") ?? [])}");
Console.WriteLine();

// Demo 2: Multi-turn conversation with context
Console.WriteLine("=== Demo 2: Multi-turn Conversation ===");
Console.WriteLine("Demonstrating how the agent remembers context across messages.");
Console.WriteLine(new string('-', 60));

// First message - establish context
await SendAndDisplayAsync(session, "My name is Alex and I'm learning about machine learning.");

// Second message - build on context
await SendAndDisplayAsync(session, "What topics should I start with?");

// Third message - agent should remember the name
await SendAndDisplayAsync(session, "Can you give me a personalized study plan?");

// Demo 3: Update session metadata and title
Console.WriteLine("\n=== Demo 3: Updating Session Metadata ===");
Console.WriteLine(new string('-', 60));

await session.SetTitleAsync("Alex's ML Learning Journey");
await session.UpdateMetadataAsync("messagesCount", 6);
await session.UpdateMetadataAsync("lastTopic", "study plan");

Console.WriteLine($"Updated Title: {session.Title}");
Console.WriteLine($"Updated At: {session.UpdatedAt:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine();

// Demo 4: Session history with pagination
Console.WriteLine("\n=== Demo 4: Paginated History ===");
Console.WriteLine(new string('-', 60));

var historyResult = await session.GetHistoryAsync(new HistoryOptions
{
    Page = 0,
    PerPage = 3
});

Console.WriteLine($"Page 1 of history (3 messages per page):");
Console.WriteLine($"Total messages: {historyResult.TotalCount}");
Console.WriteLine($"Has more pages: {historyResult.HasMore}");
Console.WriteLine();

foreach (var message in historyResult.Messages)
{
    DisplayMessage(message);
}

// Demo 5: Get specific message by ID
Console.WriteLine("\n=== Demo 5: Get Message by ID ===");
Console.WriteLine(new string('-', 60));

var allMessages = await session.GetHistoryAsync();
if (allMessages.Count > 0)
{
    var firstMessage = allMessages[0];
    Console.WriteLine($"Looking up message: {firstMessage.MessageId}");

    var foundMessage = await session.GetMessageAsync(firstMessage.MessageId);
    if (foundMessage is not null)
    {
        Console.WriteLine($"Found message:");
        DisplayMessage(foundMessage);
    }
}

// Demo 6: Search within session
Console.WriteLine("\n=== Demo 6: Search Messages ===");
Console.WriteLine(new string('-', 60));

var searchResults = await session.SearchAsync("learning", new SearchOptions
{
    MaxResults = 5
});

Console.WriteLine($"Search results for 'learning': {searchResults.Count} messages found");
foreach (var result in searchResults)
{
    Console.WriteLine($"  - [{result.Role}] {Truncate(result.Content, 60)}");
}

// Demo 7: List all sessions for a resource
Console.WriteLine("\n=== Demo 7: List Sessions ===");
Console.WriteLine(new string('-', 60));

// Create another session for the same user
var session2 = await port.GetSessionAsync("assistant", new SessionCreateOptions
{
    ResourceId = "user-123",
    Title = "Python Programming Help"
});
await session2.SendAsync("How do I write a for loop in Python?");

var sessions = await port.ListSessionsAsync("assistant", new SessionListOptions
{
    ResourceId = "user-123"
});

Console.WriteLine($"Sessions for user-123: {sessions.TotalCount}");
foreach (var info in sessions.Sessions)
{
    Console.WriteLine($"  - {info.SessionId}: {info.Title ?? "(untitled)"} (created: {info.CreatedAt:yyyy-MM-dd HH:mm})");
}

// Demo 8: Search across sessions
Console.WriteLine("\n=== Demo 8: Search Across Sessions ===");
Console.WriteLine(new string('-', 60));

var crossSearchResults = await port.SearchSessionsAsync("assistant", "learning", "user-123");

Console.WriteLine($"Cross-session search for 'learning': {crossSearchResults.Count} results");
foreach (var result in crossSearchResults)
{
    Console.WriteLine($"  - Session {result.SessionId}: [{result.Message.Role}] {Truncate(result.Message.Content, 50)}");
}

// Demo 9: Get session info without loading full session
Console.WriteLine("\n=== Demo 9: Session Info ===");
Console.WriteLine(new string('-', 60));

var sessionInfo = await port.GetSessionInfoAsync(session.SessionId);
if (sessionInfo is not null)
{
    Console.WriteLine($"Session: {sessionInfo.SessionId}");
    Console.WriteLine($"Agent: {sessionInfo.AgentName}");
    Console.WriteLine($"Title: {sessionInfo.Title}");
    Console.WriteLine($"Resource: {sessionInfo.ResourceId}");
    Console.WriteLine($"Created: {sessionInfo.CreatedAt:yyyy-MM-dd HH:mm:ss}");
    Console.WriteLine($"Updated: {sessionInfo.UpdatedAt:yyyy-MM-dd HH:mm:ss}");
}

// Demo 10: Session resumption simulation
Console.WriteLine("\n=== Demo 10: Session Resumption ===");
Console.WriteLine("Saving session ID and creating a new session reference...");
Console.WriteLine(new string('-', 60));

var savedSessionId = session.SessionId;
Console.WriteLine($"Saved Session ID: {savedSessionId}");

// Dispose the original session
await session.DisposeAsync();
Console.WriteLine("Original session disposed.");

// Resume the session
Console.WriteLine("Resuming session...");
var resumedSession = await port.GetSessionAsync("assistant", savedSessionId);
Console.WriteLine($"Session resumed: {resumedSession.SessionId}");
Console.WriteLine($"Title preserved: {resumedSession.Title}");
Console.WriteLine();

// Continue the conversation
await SendAndDisplayAsync(resumedSession, "What was my name again?");

// Demo 11: Delete session
Console.WriteLine("\n=== Demo 11: Delete Session ===");
Console.WriteLine(new string('-', 60));

Console.WriteLine($"Deleting session: {session2.SessionId}");
await session2.DisposeAsync();
await port.DeleteSessionAsync(session2.SessionId);
var deleted = true;
Console.WriteLine($"Session deleted: {deleted}");

// Verify deletion
var remainingSessions = await port.ListSessionsAsync("assistant", new SessionListOptions
{
    ResourceId = "user-123"
});
Console.WriteLine($"Remaining sessions for user-123: {remainingSessions.TotalCount}");

// Cleanup
await resumedSession.DisposeAsync();

// Interactive mode
Console.WriteLine("\n=== Interactive Session Mode ===");
Console.WriteLine("Start a conversation. Commands:");
Console.WriteLine("  'history' - Show message history");
Console.WriteLine("  'search <query>' - Search messages");
Console.WriteLine("  'title <new title>' - Set session title");
Console.WriteLine("  'meta <key> <value>' - Add metadata");
Console.WriteLine("  'new' - Start a new session");
Console.WriteLine("  'exit' - Quit");
Console.WriteLine(new string('-', 60));

var interactiveSession = await port.GetSessionAsync("assistant", new SessionCreateOptions
{
    ResourceId = "interactive-user",
    Title = "Interactive Chat"
});
Console.WriteLine($"New session: {interactiveSession.SessionId}");

while (true)
{
    Console.Write("\nYou: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        continue;

    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    if (input.Equals("history", StringComparison.OrdinalIgnoreCase))
    {
        var hist = await interactiveSession.GetHistoryAsync(new HistoryOptions { PerPage = 10 });
        Console.WriteLine($"\n--- History ({hist.TotalCount} total, showing {hist.Messages.Count}) ---");
        foreach (var msg in hist.Messages)
        {
            Console.WriteLine($"[{msg.MessageId}] [{msg.Role}]: {Truncate(msg.Content, 80)}");
        }
        Console.WriteLine("--- End History ---");
        continue;
    }

    if (input.StartsWith("search ", StringComparison.OrdinalIgnoreCase))
    {
        var query = input[7..].Trim();
        var results = await interactiveSession.SearchAsync(query);
        Console.WriteLine($"\n--- Search results for '{query}' ({results.Count} found) ---");
        foreach (var msg in results)
        {
            Console.WriteLine($"[{msg.Role}]: {Truncate(msg.Content, 80)}");
        }
        Console.WriteLine("--- End Search ---");
        continue;
    }

    if (input.StartsWith("title ", StringComparison.OrdinalIgnoreCase))
    {
        var newTitle = input[6..].Trim();
        await interactiveSession.SetTitleAsync(newTitle);
        Console.WriteLine($"Title set to: {interactiveSession.Title}");
        continue;
    }

    if (input.StartsWith("meta ", StringComparison.OrdinalIgnoreCase))
    {
        var parts = input[5..].Trim().Split(' ', 2);
        if (parts.Length == 2)
        {
            await interactiveSession.UpdateMetadataAsync(parts[0], parts[1]);
            Console.WriteLine($"Metadata updated: {parts[0]} = {parts[1]}");
        }
        continue;
    }

    if (input.Equals("new", StringComparison.OrdinalIgnoreCase))
    {
        await interactiveSession.DisposeAsync();
        interactiveSession = await port.GetSessionAsync("assistant", new SessionCreateOptions
        {
            ResourceId = "interactive-user",
            Title = "Interactive Chat"
        });
        Console.WriteLine($"New session created: {interactiveSession.SessionId}");
        continue;
    }

    Console.Write("\nAssistant: ");
    await foreach (var chunk in interactiveSession.SendStreamingAsync(input))
    {
        if (chunk.Type == AgentResponseChunkType.Content)
        {
            Console.Write(chunk.Content);
        }
    }
    Console.WriteLine();
}

await interactiveSession.DisposeAsync();
Console.WriteLine("\nGoodbye!");

async Task SendAndDisplayAsync(IAgentSession sess, string message)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"You: {message}");
    Console.ResetColor();

    Console.Write("Assistant: ");
    await foreach (var chunk in sess.SendStreamingAsync(message))
    {
        if (chunk.Type == AgentResponseChunkType.Content)
        {
            Console.Write(chunk.Content);
        }
    }
    Console.WriteLine();
    Console.WriteLine();
}

void DisplayMessage(SessionMessage message)
{
    var roleColor = message.Role switch
    {
        SessionMessageRole.User => ConsoleColor.Cyan,
        SessionMessageRole.Assistant => ConsoleColor.Green,
        SessionMessageRole.System => ConsoleColor.Yellow,
        SessionMessageRole.Tool => ConsoleColor.Magenta,
        _ => ConsoleColor.White
    };

    Console.ForegroundColor = roleColor;
    Console.Write($"[{message.MessageId}] [{message.Role}] ");
    Console.ResetColor();
    Console.WriteLine(Truncate(message.Content, 80));
}

string Truncate(string text, int maxLength)
{
    if (text.Length <= maxLength) return text;
    return text[..maxLength] + "...";
}
