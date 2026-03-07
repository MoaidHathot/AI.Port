// Streaming Chat Sample
// Demonstrates real-time streaming responses with different chunk types

using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;

Console.WriteLine("=== AI.Port Streaming Chat Sample ===");
Console.WriteLine();

var factory = new GitHubCopilotAIPortFactory();

await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()
    .AddAgent("assistant", agent => agent
        .WithModel("claude-opus-4.6")
        .WithStreaming()
        .WithSystemMessage("You are a creative writer. When asked to write something, be expressive and detailed.")
    )
);

Console.WriteLine("AI Port created with streaming enabled!");
Console.WriteLine();

// Example prompts that work well with streaming
string[] prompts =
[
    "Write a short poem about the ocean",
    "Explain how a computer works in simple terms",
    "Tell me a very short story about a robot learning to paint"
];

foreach (var prompt in prompts)
{
    Console.WriteLine(new string('=', 60));
    Console.WriteLine($"Prompt: {prompt}");
    Console.WriteLine(new string('-', 60));
    Console.WriteLine();

    await StreamResponseAsync(port, prompt);

    Console.WriteLine();
    Console.WriteLine();
}

// Interactive mode
Console.WriteLine(new string('=', 60));
Console.WriteLine("Interactive Mode - Type your messages (or 'exit' to quit):");
Console.WriteLine(new string('-', 60));

while (true)
{
    Console.Write("\nYou: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        continue;

    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    Console.WriteLine("\nAssistant: ");
    await StreamResponseAsync(port, input);
    Console.WriteLine();
}

Console.WriteLine("\nGoodbye!");

async Task StreamResponseAsync(IAIPort port, string prompt)
{
    var toolsInProgress = new Dictionary<string, string>();

    await foreach (var chunk in port.InvokeStreamingAsync("assistant", prompt))
    {
        switch (chunk.Type)
        {
            case AgentResponseChunkType.Content:
                // Write content as it streams in
                Console.Write(chunk.Content);
                break;

            case AgentResponseChunkType.Reasoning:
                // Show reasoning in a different style
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write($"[Thinking: {chunk.Content}]");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.ToolStart:
                // Track tool execution start
                if (chunk.ExecutionId != null)
                {
                    toolsInProgress[chunk.ExecutionId] = chunk.Content;
                }
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n[Tool Started: {chunk.Content} (ID: {chunk.ExecutionId})]");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.ToolComplete:
                // Show tool completion
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[Tool Completed: {chunk.Content} (ID: {chunk.ExecutionId})]");
                Console.ResetColor();
                if (chunk.ExecutionId != null)
                {
                    toolsInProgress.Remove(chunk.ExecutionId);
                }
                break;

            case AgentResponseChunkType.Idle:
                // Session is idle, processing complete
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("\n[Processing complete]");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.Error:
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[Error: {chunk.Content}]");
                Console.ResetColor();
                break;
        }
    }
}
