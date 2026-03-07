// Event Handling Sample
// Demonstrates subscribing to and handling session events

using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;
using System.Collections.Concurrent;

Console.WriteLine("=== AI.Port Event Handling Sample ===");
Console.WriteLine();

var factory = new GitHubCopilotAIPortFactory();

// Create port with tools to demonstrate tool execution events
await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()
    .AddTool(
        (int a, int b) => a + b,
        "add_numbers",
        "Adds two numbers together"
    )
    .AddTool(
        (string text) => text.ToUpper(),
        "to_uppercase",
        "Converts text to uppercase"
    )
    .AddAgent("assistant", agent => agent
        .WithModel("gpt-4o")
        .WithStreaming()
        .WithSystemMessage("You are a helpful assistant. Use the available tools when appropriate.")
    )
);

Console.WriteLine("AI Port created with event monitoring!");
Console.WriteLine();

// Get a session
var session = await port.GetSessionAsync("assistant");

// Event tracking
var eventLog = new ConcurrentQueue<(DateTime Time, string Type, string Details)>();
var toolExecutions = new ConcurrentDictionary<string, (string Name, DateTime Start)>();

// Subscribe to session events
using var subscription = session.Subscribe(evt =>
{
    var timestamp = DateTime.Now;

    switch (evt)
    {
        case SessionStartEvent startEvt:
            LogEvent(timestamp, "SESSION_START", $"Source: {startEvt.Source ?? "unknown"}");
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine($"\n[{timestamp:HH:mm:ss}] SESSION STARTED");
            Console.ResetColor();
            break;

        case UserMessageEvent userMsg:
            LogEvent(timestamp, "USER_MESSAGE", userMsg.Content[..Math.Min(50, userMsg.Content.Length)]);
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"[{timestamp:HH:mm:ss}] USER: {userMsg.Content}");
            Console.ResetColor();
            break;

        case AssistantMessageEvent assistantMsg:
            LogEvent(timestamp, "ASSISTANT_MESSAGE", assistantMsg.Content[..Math.Min(50, assistantMsg.Content.Length)]);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[{timestamp:HH:mm:ss}] ASSISTANT (complete): {assistantMsg.Content[..Math.Min(100, assistantMsg.Content.Length)]}...");
            Console.ResetColor();
            break;

        case AssistantMessageDeltaEvent delta:
            // Don't log every delta, but track them
            LogEvent(timestamp, "ASSISTANT_DELTA", $"{delta.DeltaContent.Length} chars");
            // Write streaming content without newline
            Console.Write(delta.DeltaContent);
            break;

        case AssistantReasoningEvent reasoning:
            LogEvent(timestamp, "REASONING", reasoning.Content[..Math.Min(50, reasoning.Content.Length)]);
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"\n[{timestamp:HH:mm:ss}] REASONING: {reasoning.Content}");
            Console.ResetColor();
            break;

        case AssistantReasoningDeltaEvent reasoningDelta:
            LogEvent(timestamp, "REASONING_DELTA", $"{reasoningDelta.DeltaContent.Length} chars");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write(reasoningDelta.DeltaContent);
            Console.ResetColor();
            break;

        case ToolExecutionStartEvent toolStart:
            toolExecutions[toolStart.ExecutionId] = (toolStart.ToolName, timestamp);
            LogEvent(timestamp, "TOOL_START", $"{toolStart.ToolName} (ID: {toolStart.ExecutionId})");

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"\n[{timestamp:HH:mm:ss}] TOOL STARTED: {toolStart.ToolName}");
            Console.WriteLine($"    Execution ID: {toolStart.ExecutionId}");
            if (toolStart.Arguments != null)
                Console.WriteLine($"    Arguments: {toolStart.Arguments}");
            if (toolStart.McpServerName != null)
                Console.WriteLine($"    MCP Server: {toolStart.McpServerName}");
            if (toolStart.ParentExecutionId != null)
                Console.WriteLine($"    Parent: {toolStart.ParentExecutionId}");
            Console.ResetColor();
            break;

        case ToolExecutionCompleteEvent toolComplete:
            var duration = "unknown";
            if (toolExecutions.TryRemove(toolComplete.ExecutionId, out var toolInfo))
            {
                duration = $"{(timestamp - toolInfo.Start).TotalMilliseconds:F0}ms";
            }
            LogEvent(timestamp, "TOOL_COMPLETE", $"{toolComplete.ToolName} ({duration})");

            Console.ForegroundColor = toolComplete.Success ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"[{timestamp:HH:mm:ss}] TOOL COMPLETED: {toolComplete.ToolName}");
            Console.WriteLine($"    Execution ID: {toolComplete.ExecutionId}");
            Console.WriteLine($"    Success: {toolComplete.Success}");
            Console.WriteLine($"    Duration: {duration}");
            if (toolComplete.Result != null)
                Console.WriteLine($"    Result: {toolComplete.Result}");
            if (toolComplete.Error != null)
                Console.WriteLine($"    Error: {toolComplete.Error}");
            Console.ResetColor();
            break;

        case SessionCompactionStartEvent:
            LogEvent(timestamp, "COMPACTION_START", "Context compaction initiated");
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine($"\n[{timestamp:HH:mm:ss}] COMPACTION STARTED");
            Console.ResetColor();
            break;

        case SessionCompactionCompleteEvent compaction:
            LogEvent(timestamp, "COMPACTION_COMPLETE", $"{compaction.TokensBefore} -> {compaction.TokensAfter}");
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine($"[{timestamp:HH:mm:ss}] COMPACTION COMPLETE");
            Console.WriteLine($"    Tokens: {compaction.TokensBefore} -> {compaction.TokensAfter}");
            Console.WriteLine($"    Reduction: {100 - (compaction.TokensAfter * 100 / compaction.TokensBefore)}%");
            Console.ResetColor();
            break;

        case SessionIdleEvent:
            LogEvent(timestamp, "SESSION_IDLE", "Processing complete");
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine($"\n[{timestamp:HH:mm:ss}] SESSION IDLE");
            Console.ResetColor();
            break;

        case SessionErrorEvent error:
            LogEvent(timestamp, "SESSION_ERROR", error.Message);
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n[{timestamp:HH:mm:ss}] ERROR: {error.Message}");
            Console.ResetColor();
            break;

        default:
            LogEvent(timestamp, evt.Type.ToUpperInvariant(), "Unknown event");
            Console.WriteLine($"[{timestamp:HH:mm:ss}] Unknown event: {evt.Type}");
            break;
    }
});

void LogEvent(DateTime time, string type, string details)
{
    eventLog.Enqueue((time, type, details));
}

// Demo: Send messages that will trigger different events
Console.WriteLine("=== Demo: Triggering Various Events ===");
Console.WriteLine(new string('-', 60));

// Simple message
Console.WriteLine("\n--- Test 1: Simple Message ---");
var response1 = await session.SendAsync("Say hello in exactly 5 words.");
Console.WriteLine();

// Message that uses tools
Console.WriteLine("\n--- Test 2: Tool Usage ---");
var response2 = await session.SendAsync("Please add 15 and 27 using the add_numbers tool.");
Console.WriteLine();

// Another tool
Console.WriteLine("\n--- Test 3: Another Tool ---");
var response3 = await session.SendAsync("Convert 'hello world' to uppercase using the tool.");
Console.WriteLine();

// Print event summary
Console.WriteLine("\n=== Event Summary ===");
Console.WriteLine(new string('-', 60));
Console.WriteLine($"Total events captured: {eventLog.Count}");
Console.WriteLine();

var eventsByType = eventLog
    .GroupBy(e => e.Type)
    .OrderByDescending(g => g.Count());

Console.WriteLine("Events by type:");
foreach (var group in eventsByType)
{
    Console.WriteLine($"  {group.Key}: {group.Count()}");
}

Console.WriteLine();
Console.WriteLine("Event timeline (last 20):");
foreach (var evt in eventLog.TakeLast(20))
{
    Console.WriteLine($"  [{evt.Time:HH:mm:ss.fff}] {evt.Type,-20} {evt.Details}");
}

// Interactive mode with event monitoring
Console.WriteLine("\n=== Interactive Mode ===");
Console.WriteLine("Events will be logged as they occur.");
Console.WriteLine("Type 'log' to see event summary, 'exit' to quit.");
Console.WriteLine(new string('-', 60));

while (true)
{
    Console.Write("\nYou: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        continue;

    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    if (input.Equals("log", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine($"\n--- Event Log ({eventLog.Count} events) ---");
        foreach (var evt in eventLog.TakeLast(10))
        {
            Console.WriteLine($"[{evt.Time:HH:mm:ss.fff}] {evt.Type}: {evt.Details}");
        }
        continue;
    }

    // Send message - events will be logged by the subscription
    Console.WriteLine("\nAssistant: ");
    await session.SendAsync(input);
}

await session.DisposeAsync();
Console.WriteLine("\nGoodbye!");
