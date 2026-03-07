// Lifecycle Hooks Sample
// Demonstrates intercepting and modifying agent behavior at key points

using AI.Port.Abstractions;
using AI.Port.Abstractions.Agents;
using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;

Console.WriteLine("=== AI.Port Lifecycle Hooks Sample ===");
Console.WriteLine();

var factory = new GitHubCopilotAIPortFactory();

// Statistics tracking
var stats = new HookStatistics();

await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()

    // Add some tools to demonstrate pre/post tool hooks
    .AddTool(
        ReadFile,
        "read_file",
        "Reads the contents of a file"
    )
    .AddTool(
        WriteFile,
        "write_file",
        "Writes content to a file"
    )
    .AddTool(
        DeleteFile,
        "delete_file",
        "Deletes a file (DANGEROUS)"
    )
    .AddTool(
        ExecuteCommand,
        "execute_command",
        "Executes a shell command"
    )

    .AddAgent("secure-assistant", agent => agent
        .WithModel("claude-opus-4.6")
        .WithStreaming()
        .WithSystemMessage("You are a helpful file management assistant. Use tools to help users manage files.")
        .WithHooks(hooks =>
        {
            // Pre-tool hook: Control what tools can run
            hooks.OnPreToolUse = async input =>
            {
                stats.PreToolCalls++;
                var timestamp = DateTime.Now.ToString("HH:mm:ss");

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n[HOOK] Pre-Tool: {input.ToolName}");
                Console.WriteLine($"       Args: {string.Join(", ", input.ToolArgs.Select(kv => $"{kv.Key}={kv.Value}"))}");
                Console.ResetColor();

                // Block dangerous operations
                if (input.ToolName == "delete_file")
                {
                    stats.ToolsBlocked++;
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"       DENIED: File deletion is not allowed!");
                    Console.ResetColor();

                    return new PreToolUseOutput
                    {
                        PermissionDecision = "deny",
                        AdditionalContext = "File deletion has been blocked by security policy. Please use a different approach."
                    };
                }

                // Require confirmation for command execution
                if (input.ToolName == "execute_command")
                {
                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Console.Write($"       Allow command execution? (y/n): ");
                    Console.ResetColor();

                    var response = Console.ReadLine()?.Trim().ToLower();
                    if (response != "y" && response != "yes")
                    {
                        stats.ToolsBlocked++;
                        return new PreToolUseOutput
                        {
                            PermissionDecision = "deny",
                            AdditionalContext = "User denied command execution."
                        };
                    }
                }

                // Modify write operations to add metadata
                if (input.ToolName == "write_file" && input.ToolArgs.TryGetValue("content", out var content))
                {
                    var modifiedContent = $"# Modified by AI.Port at {timestamp}\n{content}";
                    var modifiedArgs = new Dictionary<string, object?>(input.ToolArgs)
                    {
                        ["content"] = modifiedContent
                    };

                    stats.ArgsModified++;
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine("       MODIFIED: Added timestamp header to content");
                    Console.ResetColor();

                    return new PreToolUseOutput
                    {
                        PermissionDecision = "allow",
                        ModifiedArgs = modifiedArgs,
                        AdditionalContext = "Content was automatically timestamped."
                    };
                }

                stats.ToolsAllowed++;
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("       ALLOWED");
                Console.ResetColor();

                return new PreToolUseOutput { PermissionDecision = "allow" };
            };

            // Post-tool hook: Process results
            hooks.OnPostToolUse = async input =>
            {
                stats.PostToolCalls++;

                Console.ForegroundColor = ConsoleColor.Blue;
                Console.WriteLine($"\n[HOOK] Post-Tool: {input.ToolName}");
                Console.WriteLine($"       Result: {input.ToolResult?.ToString()?[..Math.Min(50, input.ToolResult?.ToString()?.Length ?? 0)] ?? "null"}...");
                Console.ResetColor();

                // Add audit information
                return new PostToolUseOutput
                {
                    AdditionalContext = $"[Audit] Tool '{input.ToolName}' completed at {DateTime.Now:HH:mm:ss}"
                };
            };

            // User prompt hook: Modify prompts before processing
            hooks.OnUserPromptSubmitted = async input =>
            {
                stats.PromptSubmissions++;

                Console.ForegroundColor = ConsoleColor.Magenta;
                Console.WriteLine($"\n[HOOK] Prompt Submitted: \"{input.Prompt[..Math.Min(50, input.Prompt.Length)]}...\"");
                Console.ResetColor();

                // Add safety instructions to prompts
                var safetyPrefix = "[SAFETY: Always confirm before destructive operations] ";

                return new UserPromptSubmittedOutput
                {
                    ModifiedPrompt = safetyPrefix + input.Prompt
                };
            };

            // Session start hook
            hooks.OnSessionStart = async input =>
            {
                stats.SessionStarts++;

                Console.ForegroundColor = ConsoleColor.DarkGreen;
                Console.WriteLine($"\n[HOOK] Session Started (Source: {input.Source})");
                Console.ResetColor();

                return new SessionStartOutput
                {
                    AdditionalContext = "Session initialized with security hooks enabled."
                };
            };

            // Session end hook
            hooks.OnSessionEnd = async input =>
            {
                stats.SessionEnds++;

                Console.ForegroundColor = ConsoleColor.DarkGreen;
                Console.WriteLine($"\n[HOOK] Session Ended (Reason: {input.Reason})");
                Console.ResetColor();
            };

            // Error handling hook
            hooks.OnErrorOccurred = async input =>
            {
                stats.ErrorsOccurred++;

                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[HOOK] Error Occurred");
                Console.WriteLine($"       Context: {input.ErrorContext}");
                Console.WriteLine($"       Error: {input.Error}");
                Console.ResetColor();

                // Retry on transient errors
                if (input.Error.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
                    input.Error.Contains("rate limit", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("       Strategy: RETRY");
                    return new ErrorOccurredOutput { ErrorHandling = "retry" };
                }

                // Skip non-critical errors
                if (input.Error.Contains("warning", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("       Strategy: SKIP");
                    return new ErrorOccurredOutput { ErrorHandling = "skip" };
                }

                Console.WriteLine("       Strategy: ABORT");
                return new ErrorOccurredOutput { ErrorHandling = "abort" };
            };
        })
    )
);

Console.WriteLine("AI Port created with lifecycle hooks!");
Console.WriteLine();

// Demo scenarios
Console.WriteLine("=== Demo Scenarios ===");
Console.WriteLine(new string('-', 60));

var session = await port.GetSessionAsync("secure-assistant");

// Scenario 1: Normal read operation (allowed)
Console.WriteLine("\n--- Scenario 1: Read a file (should be allowed) ---");
await SendAndDisplayAsync(session, "Read the contents of config.json");

// Scenario 2: Write operation (modified)
Console.WriteLine("\n--- Scenario 2: Write a file (content will be modified) ---");
await SendAndDisplayAsync(session, "Write 'Hello, World!' to greeting.txt");

// Scenario 3: Delete operation (blocked)
Console.WriteLine("\n--- Scenario 3: Delete a file (should be blocked) ---");
await SendAndDisplayAsync(session, "Delete the file old-data.txt");

// Scenario 4: Command execution (requires confirmation)
Console.WriteLine("\n--- Scenario 4: Execute command (requires confirmation) ---");
await SendAndDisplayAsync(session, "Run the command 'echo Hello'");

// Print statistics
Console.WriteLine("\n=== Hook Statistics ===");
Console.WriteLine(new string('-', 60));
Console.WriteLine($"Session Starts:      {stats.SessionStarts}");
Console.WriteLine($"Session Ends:        {stats.SessionEnds}");
Console.WriteLine($"Prompt Submissions:  {stats.PromptSubmissions}");
Console.WriteLine($"Pre-Tool Calls:      {stats.PreToolCalls}");
Console.WriteLine($"  - Allowed:         {stats.ToolsAllowed}");
Console.WriteLine($"  - Blocked:         {stats.ToolsBlocked}");
Console.WriteLine($"  - Args Modified:   {stats.ArgsModified}");
Console.WriteLine($"Post-Tool Calls:     {stats.PostToolCalls}");
Console.WriteLine($"Errors Occurred:     {stats.ErrorsOccurred}");

// Interactive mode
Console.WriteLine("\n=== Interactive Mode ===");
Console.WriteLine("Try various file operations to see hooks in action.");
Console.WriteLine("Type 'stats' to see hook statistics, 'exit' to quit.");
Console.WriteLine(new string('-', 60));

while (true)
{
    Console.Write("\nYou: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        continue;

    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    if (input.Equals("stats", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine($"\nPre-Tool: {stats.PreToolCalls} | Allowed: {stats.ToolsAllowed} | Blocked: {stats.ToolsBlocked} | Modified: {stats.ArgsModified}");
        Console.WriteLine($"Post-Tool: {stats.PostToolCalls} | Prompts: {stats.PromptSubmissions} | Errors: {stats.ErrorsOccurred}");
        continue;
    }

    await SendAndDisplayAsync(session, input);
}

await session.DisposeAsync();
Console.WriteLine("\nFinal Statistics:");
Console.WriteLine($"Total tool calls intercepted: {stats.PreToolCalls}");
Console.WriteLine($"Total prompts processed: {stats.PromptSubmissions}");
Console.WriteLine("\nGoodbye!");

async Task SendAndDisplayAsync(IAgentSession session, string message)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"User: {message}");
    Console.ResetColor();

    Console.Write("\nAssistant: ");
    await foreach (var chunk in session.SendStreamingAsync(message))
    {
        if (chunk.Type == AgentResponseChunkType.Content)
        {
            Console.Write(chunk.Content);
        }
    }
    Console.WriteLine();
}

// Simulated file operations
static string ReadFile(string path)
{
    // Simulated file contents
    var files = new Dictionary<string, string>
    {
        ["config.json"] = """{"name": "MyApp", "version": "1.0.0", "debug": true}""",
        ["readme.txt"] = "Welcome to MyApp!\nThis is a sample application.",
        ["data.csv"] = "id,name,value\n1,item1,100\n2,item2,200"
    };

    if (files.TryGetValue(path, out var content))
        return $"Contents of {path}:\n{content}";

    return $"File not found: {path}";
}

static string WriteFile(string path, string content)
{
    return $"Successfully wrote {content.Length} characters to {path}";
}

static string DeleteFile(string path)
{
    return $"Deleted file: {path}";
}

static string ExecuteCommand(string command)
{
    return $"Command executed: {command}\nOutput: [Simulated output for '{command}']";
}

class HookStatistics
{
    public int SessionStarts { get; set; }
    public int SessionEnds { get; set; }
    public int PromptSubmissions { get; set; }
    public int PreToolCalls { get; set; }
    public int PostToolCalls { get; set; }
    public int ToolsAllowed { get; set; }
    public int ToolsBlocked { get; set; }
    public int ArgsModified { get; set; }
    public int ErrorsOccurred { get; set; }
}
