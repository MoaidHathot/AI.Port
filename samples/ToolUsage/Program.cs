// Tool Usage Sample
// Demonstrates AI Functions - custom tools that the agent can invoke

using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;

Console.WriteLine("=== AI.Port Tool Usage Sample ===");
Console.WriteLine();

var factory = new GitHubCopilotAIPortFactory();

// Create port with custom tools
await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()

    // Add custom AI Function tools
    .AddTool(
        GetCurrentTime,
        "get_current_time",
        "Gets the current date and time in the specified timezone"
    )
    .AddTool(
        Calculate,
        "calculate",
        "Performs mathematical calculations. Supports basic operations (+, -, *, /, ^) and functions (sqrt, sin, cos, tan, log)"
    )
    .AddTool(
        GetWeather,
        "get_weather",
        "Gets the current weather for a specified city (simulated data)"
    )
    .AddTool(
        SearchFiles,
        "search_files",
        "Searches for files matching a pattern in a directory (simulated)"
    )
    .AddTool(
        TranslateText,
        "translate",
        "Translates text from one language to another (simulated)"
    )

    // Configure agent with access to tools
    .AddAgent("assistant", agent => agent
        .WithModel("claude-opus-4.6")
        .WithStreaming()
        .WithSystemMessage("""
            You are a helpful assistant with access to various tools.
            Use the available tools when appropriate to help users.
            Always explain what tools you're using and why.
            """)
    )
);

Console.WriteLine("AI Port created with custom tools!");
Console.WriteLine("Available tools: get_current_time, calculate, get_weather, search_files, translate");
Console.WriteLine();

// Demo prompts that will trigger tool usage
string[] prompts =
[
    "What time is it now in New York?",
    "Calculate the square root of 144 plus 25 squared",
    "What's the weather like in Tokyo?",
    "Find all C# files in the src directory",
    "Translate 'Hello, how are you?' to Spanish and French"
];

foreach (var prompt in prompts)
{
    Console.WriteLine(new string('=', 70));
    Console.WriteLine($"User: {prompt}");
    Console.WriteLine(new string('-', 70));

    await foreach (var chunk in port.InvokeStreamingAsync("assistant", prompt))
    {
        switch (chunk.Type)
        {
            case AgentResponseChunkType.Content:
                Console.Write(chunk.Content);
                break;

            case AgentResponseChunkType.ToolStart:
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"\n>>> Tool Invoked: {chunk.Content} [ID: {chunk.ExecutionId}]");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.ToolComplete:
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"<<< Tool Complete: {chunk.Content} [ID: {chunk.ExecutionId}]");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.Error:
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: {chunk.Content}");
                Console.ResetColor();
                break;
        }
    }

    Console.WriteLine();
    Console.WriteLine();
}

// Interactive mode
Console.WriteLine(new string('=', 70));
Console.WriteLine("Interactive Mode - Try asking questions that use the tools!");
Console.WriteLine("Examples:");
Console.WriteLine("  - 'What time is it in London?'");
Console.WriteLine("  - 'Calculate 15% tip on $85.50'");
Console.WriteLine("  - 'What's the weather in Paris?'");
Console.WriteLine("Type 'exit' to quit.");
Console.WriteLine(new string('-', 70));

while (true)
{
    Console.Write("\nYou: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        continue;

    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    Console.WriteLine("\nAssistant:");
    await foreach (var chunk in port.InvokeStreamingAsync("assistant", input))
    {
        switch (chunk.Type)
        {
            case AgentResponseChunkType.Content:
                Console.Write(chunk.Content);
                break;
            case AgentResponseChunkType.ToolStart:
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"\n>>> {chunk.Content}");
                Console.ResetColor();
                break;
            case AgentResponseChunkType.ToolComplete:
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"<<< {chunk.Content}");
                Console.ResetColor();
                break;
        }
    }
    Console.WriteLine();
}

Console.WriteLine("\nGoodbye!");

// Tool implementations

static string GetCurrentTime(string timezone = "UTC")
{
    try
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(timezone);
        var time = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
        return $"Current time in {timezone}: {time:yyyy-MM-dd HH:mm:ss}";
    }
    catch
    {
        // Try common timezone mappings
        var mapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["New York"] = "Eastern Standard Time",
            ["Los Angeles"] = "Pacific Standard Time",
            ["London"] = "GMT Standard Time",
            ["Tokyo"] = "Tokyo Standard Time",
            ["Paris"] = "Romance Standard Time",
            ["Sydney"] = "AUS Eastern Standard Time"
        };

        if (mapping.TryGetValue(timezone, out var tzId))
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(tzId);
            var time = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            return $"Current time in {timezone}: {time:yyyy-MM-dd HH:mm:ss}";
        }

        return $"Current UTC time: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} (Unknown timezone: {timezone})";
    }
}

static string Calculate(string expression)
{
    try
    {
        // Simple expression evaluator
        var result = EvaluateExpression(expression);
        return $"Result: {expression} = {result}";
    }
    catch (Exception ex)
    {
        return $"Calculation error: {ex.Message}";
    }
}

static double EvaluateExpression(string expr)
{
    // Handle functions first
    expr = System.Text.RegularExpressions.Regex.Replace(expr, @"sqrt\(([^)]+)\)",
        m => Math.Sqrt(double.Parse(m.Groups[1].Value)).ToString());
    expr = System.Text.RegularExpressions.Regex.Replace(expr, @"sin\(([^)]+)\)",
        m => Math.Sin(double.Parse(m.Groups[1].Value) * Math.PI / 180).ToString());
    expr = System.Text.RegularExpressions.Regex.Replace(expr, @"cos\(([^)]+)\)",
        m => Math.Cos(double.Parse(m.Groups[1].Value) * Math.PI / 180).ToString());
    expr = System.Text.RegularExpressions.Regex.Replace(expr, @"tan\(([^)]+)\)",
        m => Math.Tan(double.Parse(m.Groups[1].Value) * Math.PI / 180).ToString());
    expr = System.Text.RegularExpressions.Regex.Replace(expr, @"log\(([^)]+)\)",
        m => Math.Log10(double.Parse(m.Groups[1].Value)).ToString());

    // Simple evaluation using DataTable (handles +, -, *, /)
    expr = expr.Replace("^", "**"); // Power notation
    var table = new System.Data.DataTable();
    return Convert.ToDouble(table.Compute(expr.Replace("**", "^").Replace("^", " ^ "), null));
}

static string GetWeather(string city)
{
    // Simulated weather data
    var random = new Random(city.GetHashCode());
    var conditions = new[] { "Sunny", "Partly Cloudy", "Cloudy", "Rainy", "Stormy", "Snowy", "Foggy" };
    var condition = conditions[random.Next(conditions.Length)];
    var tempC = random.Next(-10, 35);
    var tempF = (int)(tempC * 9.0 / 5.0 + 32);
    var humidity = random.Next(30, 90);
    var windSpeed = random.Next(0, 50);

    return $"""
        Weather in {city}:
        - Condition: {condition}
        - Temperature: {tempC}°C / {tempF}°F
        - Humidity: {humidity}%
        - Wind Speed: {windSpeed} km/h
        (Note: This is simulated data for demonstration purposes)
        """;
}

static string SearchFiles(string pattern, string directory = ".")
{
    // Simulated file search
    var simulatedFiles = new Dictionary<string, string[]>
    {
        ["*.cs"] = ["Program.cs", "Startup.cs", "Services/UserService.cs", "Models/User.cs", "Controllers/ApiController.cs"],
        ["*.json"] = ["appsettings.json", "package.json", "tsconfig.json"],
        ["*.md"] = ["README.md", "CHANGELOG.md", "docs/API.md"],
        ["*.txt"] = ["notes.txt", "todo.txt", "logs/app.txt"]
    };

    var matchingPattern = simulatedFiles.Keys
        .FirstOrDefault(k => pattern.Contains(k.TrimStart('*')) || k.Contains(pattern.TrimStart('*')));

    if (matchingPattern != null)
    {
        var files = simulatedFiles[matchingPattern];
        return $"Found {files.Length} files matching '{pattern}' in '{directory}':\n" +
               string.Join("\n", files.Select(f => $"  - {f}"));
    }

    return $"No files found matching '{pattern}' in '{directory}'";
}

static string TranslateText(string text, string targetLanguage, string sourceLanguage = "English")
{
    // Simulated translations
    var translations = new Dictionary<string, Dictionary<string, string>>
    {
        ["Hello, how are you?"] = new()
        {
            ["Spanish"] = "Hola, ¿cómo estás?",
            ["French"] = "Bonjour, comment allez-vous?",
            ["German"] = "Hallo, wie geht es dir?",
            ["Italian"] = "Ciao, come stai?",
            ["Japanese"] = "こんにちは、お元気ですか？",
            ["Chinese"] = "你好，你好吗？"
        },
        ["Thank you"] = new()
        {
            ["Spanish"] = "Gracias",
            ["French"] = "Merci",
            ["German"] = "Danke",
            ["Italian"] = "Grazie",
            ["Japanese"] = "ありがとう",
            ["Chinese"] = "谢谢"
        },
        ["Goodbye"] = new()
        {
            ["Spanish"] = "Adiós",
            ["French"] = "Au revoir",
            ["German"] = "Auf Wiedersehen",
            ["Italian"] = "Arrivederci",
            ["Japanese"] = "さようなら",
            ["Chinese"] = "再见"
        }
    };

    // Try exact match first
    if (translations.TryGetValue(text, out var langMap) &&
        langMap.TryGetValue(targetLanguage, out var translation))
    {
        return $"Translation ({sourceLanguage} → {targetLanguage}):\n\"{text}\" → \"{translation}\"";
    }

    // Simulated translation for unknown text
    return $"Translation ({sourceLanguage} → {targetLanguage}):\n\"{text}\" → \"[Simulated {targetLanguage} translation of: {text}]\"";
}
