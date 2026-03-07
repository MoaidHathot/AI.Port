// Session Management Sample
// Demonstrates session persistence, history, and multi-turn conversations

using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;

Console.WriteLine("=== AI.Port Session Management Sample ===");
Console.WriteLine();

var factory = new GitHubCopilotAIPortFactory();

await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()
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

// Demo 1: Multi-turn conversation with context
Console.WriteLine("=== Demo 1: Multi-turn Conversation ===");
Console.WriteLine("Demonstrating how the agent remembers context across messages.");
Console.WriteLine(new string('-', 60));

var session = await port.GetSessionAsync("assistant");
Console.WriteLine($"Session created: {session.SessionId}");
Console.WriteLine();

// First message - establish context
await SendAndDisplayAsync(session, "My name is Alex and I'm learning about machine learning.");

// Second message - build on context
await SendAndDisplayAsync(session, "What topics should I start with?");

// Third message - agent should remember the name
await SendAndDisplayAsync(session, "Can you give me a personalized study plan?");

// Demo 2: Session history
Console.WriteLine("\n=== Demo 2: Session History ===");
Console.WriteLine(new string('-', 60));

var history = await session.GetHistoryAsync();
Console.WriteLine($"Session contains {history.Count} messages:");
Console.WriteLine();

foreach (var message in history)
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
    Console.Write($"[{message.Role}] ");
    Console.ResetColor();

    // Truncate long messages for display
    var content = message.Content.Length > 100
        ? message.Content[..100] + "..."
        : message.Content;
    Console.WriteLine(content);
}

// Demo 3: Session resumption simulation
Console.WriteLine("\n=== Demo 3: Session Resumption ===");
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
Console.WriteLine();

// Continue the conversation
await SendAndDisplayAsync(resumedSession, "What was my name again?");

// Demo 4: Multiple parallel sessions
Console.WriteLine("\n=== Demo 4: Multiple Sessions ===");
Console.WriteLine("Creating multiple independent sessions...");
Console.WriteLine(new string('-', 60));

var session1 = await port.GetSessionAsync("assistant");
var session2 = await port.GetSessionAsync("assistant");

Console.WriteLine($"Session 1: {session1.SessionId}");
Console.WriteLine($"Session 2: {session2.SessionId}");
Console.WriteLine();

// Each session has independent context
await session1.SendAsync("Remember the number 42.");
await session2.SendAsync("Remember the color blue.");

Console.WriteLine("Session 1 context:");
var response1 = await session1.SendAsync("What number did I tell you to remember?");
Console.WriteLine($"  Answer: {response1.Content}");

Console.WriteLine("\nSession 2 context:");
var response2 = await session2.SendAsync("What color did I tell you to remember?");
Console.WriteLine($"  Answer: {response2.Content}");

// Cleanup
await session1.DisposeAsync();
await session2.DisposeAsync();
await resumedSession.DisposeAsync();

// Interactive mode
Console.WriteLine("\n=== Interactive Session Mode ===");
Console.WriteLine("Start a conversation. Type 'history' to see message history.");
Console.WriteLine("Type 'new' to start a new session. Type 'exit' to quit.");
Console.WriteLine(new string('-', 60));

var interactiveSession = await port.GetSessionAsync("assistant");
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
        var hist = await interactiveSession.GetHistoryAsync();
        Console.WriteLine($"\n--- History ({hist.Count} messages) ---");
        foreach (var msg in hist)
        {
            Console.WriteLine($"[{msg.Role}]: {msg.Content[..Math.Min(80, msg.Content.Length)]}...");
        }
        Console.WriteLine("--- End History ---");
        continue;
    }

    if (input.Equals("new", StringComparison.OrdinalIgnoreCase))
    {
        await interactiveSession.DisposeAsync();
        interactiveSession = await port.GetSessionAsync("assistant");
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

async Task SendAndDisplayAsync(IAgentSession session, string message)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"You: {message}");
    Console.ResetColor();

    Console.Write("Assistant: ");
    await foreach (var chunk in session.SendStreamingAsync(message))
    {
        if (chunk.Type == AgentResponseChunkType.Content)
        {
            Console.Write(chunk.Content);
        }
    }
    Console.WriteLine();
    Console.WriteLine();
}
