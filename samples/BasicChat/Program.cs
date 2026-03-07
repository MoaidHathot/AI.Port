// Basic Chat Sample
// Demonstrates simple Q&A interaction with an AI agent

using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;

Console.WriteLine("=== AI.Port Basic Chat Sample ===");
Console.WriteLine();

// Create the factory
var factory = new GitHubCopilotAIPortFactory();

// Create an AI Port with a simple agent configuration
await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()
    .AddAgent("assistant", agent => agent
        .WithModel("claude-opus-4.6")
        .WithSystemMessage("You are a helpful assistant. Keep your responses concise and informative.")
    )
);

Console.WriteLine("AI Port created successfully!");
Console.WriteLine($"Available agents: {string.Join(", ", port.Agents)}");
Console.WriteLine();

// Simple chat loop
Console.WriteLine("Type your messages (or 'exit' to quit):");
Console.WriteLine(new string('-', 50));

while (true)
{
    Console.Write("\nYou: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        continue;

    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    try
    {
        var response = await port.InvokeAsync("assistant", input);
        Console.WriteLine($"\nAssistant: {response.Content}");

        // Show session ID for reference
        Console.WriteLine($"\n[Session: {response.SessionId}]");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nError: {ex.Message}");
    }
}

Console.WriteLine("\nGoodbye!");
