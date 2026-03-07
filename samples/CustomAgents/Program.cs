// Custom Agents (Sub-Agents) Sample
// Demonstrates how to configure custom agents with specialized capabilities,
// including per-agent tools, MCP servers, and sub-agent lifecycle events.

using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;

Console.WriteLine("=== AI.Port Custom Agents Sample ===");
Console.WriteLine();

var factory = new GitHubCopilotAIPortFactory();

// Create port with multiple custom agents
await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()

    // Add tools at the port level - these can be referenced by custom agents
    .AddTool(
        GetCurrentTime,
        "get_current_time",
        "Gets the current date and time in the specified timezone"
    )
    .AddTool(
        AnalyzeComplexity,
        "analyze_complexity",
        "Analyzes cyclomatic complexity of code"
    )
    .AddTool(
        CheckSecurityPatterns,
        "check_security",
        "Checks code for common security vulnerabilities"
    )
    .AddTool(
        CalculateStatistics,
        "calculate_stats",
        "Calculates statistical measures for a dataset"
    )
    .AddTool(
        DetectAnomalies,
        "detect_anomalies",
        "Detects anomalies in data using statistical methods"
    )
    .AddTool(
        GenerateApiDocs,
        "generate_api_docs",
        "Generates API documentation in OpenAPI format"
    )

    // =========================================================================
    // PORT-LEVEL MCP SERVERS
    // =========================================================================
    // MCP servers can also be added at the port level, making all their tools
    // available to ALL agents. This is useful for shared infrastructure tools.
    //
    // METHOD 1: Simple inline configuration
    // .AddMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/workspace")
    //
    // METHOD 2: Using the fluent builder for advanced configuration
    // .AddMcpServer("postgres", "npx", mcpBuilder => mcpBuilder
    //     .WithArguments("-y", "@modelcontextprotocol/server-postgres")
    //     .WithEnvironment("DATABASE_URL", "postgresql://localhost:5432/mydb")
    //     .WithWorkingDirectory("/app"))
    //
    // METHOD 3: Load multiple MCP servers from a JSON configuration file
    // This is ideal for loading MCP servers from claude_desktop_config.json
    // or other standard MCP configuration files.
    // .AddMcpServersFromFile("mcp-servers.json")
    //
    // METHOD 4: Load MCP servers from inline JSON content
    // .AddMcpServersFromJson("""
    //     {
    //         "mcpServers": {
    //             "filesystem": {
    //                 "command": "npx",
    //                 "args": ["-y", "@modelcontextprotocol/server-filesystem", "/workspace"]
    //             },
    //             "git": {
    //                 "command": "uvx",
    //                 "args": ["mcp-server-git", "--repository", "."]
    //             }
    //         }
    //     }
    //     """)
    // =========================================================================

    // Configure the main agent with custom sub-agents
    .AddAgent("assistant", agent => agent
        .WithModel("claude-opus-4.6")
        .WithStreaming()
        .WithSystemMessage("""
            You are an orchestrating assistant with access to specialized sub-agents.
            When a task requires specialized expertise, delegate to the appropriate sub-agent.
            
            Available sub-agents:
            - code_reviewer: Reviews code for quality, security, and best practices
            - data_analyst: Analyzes data and provides statistical insights
            - documentation_writer: Creates clear, professional documentation
            
            Always explain which sub-agent you're delegating to and why.
            """)

        // Sub-agent 1: Code Reviewer
        .WithCustomAgent(
            name: "code_reviewer",
            prompt: """
                You are an expert code reviewer specializing in:
                - Security vulnerability detection (SQL injection, XSS, etc.)
                - Performance optimization opportunities
                - Code quality and maintainability
                - Design pattern recommendations
                - Test coverage suggestions
                
                When reviewing code:
                1. Start with a security assessment
                2. Identify performance bottlenecks
                3. Check for code smells and anti-patterns
                4. Suggest specific improvements with examples
                5. Rate the overall code quality (1-10)
                
                Be constructive and educational in your feedback.
                """,
            configure: builder => builder
                .WithDisplayName("Code Reviewer")
                .WithDescription("Reviews code for quality, security vulnerabilities, and best practices")
                .WithTools("analyze_complexity", "check_security")
        )

        // Sub-agent 2: Data Analyst
        .WithCustomAgent(
            name: "data_analyst",
            prompt: """
                You are a data analyst expert with strong skills in:
                - Statistical analysis (mean, median, standard deviation, etc.)
                - Trend identification and forecasting
                - Data visualization recommendations
                - Correlation and regression analysis
                - Anomaly detection
                
                When analyzing data:
                1. Summarize the dataset characteristics
                2. Identify key patterns and trends
                3. Calculate relevant statistics
                4. Highlight anomalies or outliers
                5. Provide actionable insights
                
                Always explain your methodology and findings clearly.
                """,
            configure: builder => builder
                .WithDisplayName("Data Analyst")
                .WithDescription("Analyzes data, performs statistical calculations, and provides insights")
                .WithTools("calculate_stats", "detect_anomalies")
        )

        // Sub-agent 3: Documentation Writer
        .WithCustomAgent(
            name: "documentation_writer",
            prompt: """
                You are a technical documentation specialist skilled in:
                - API documentation (OpenAPI, REST, GraphQL)
                - Code documentation (XML docs, JSDoc, etc.)
                - User guides and tutorials
                - Architecture documentation
                - README files and quick-start guides
                
                Documentation principles:
                1. Clear and concise language
                2. Practical examples for every concept
                3. Consistent formatting and structure
                4. Progressive disclosure of complexity
                5. Accessibility for different skill levels
                
                Always include code examples and usage scenarios.
                """,
            configure: builder => builder
                .WithDisplayName("Documentation Writer")
                .WithDescription("Creates clear, professional documentation for code and APIs")
                .WithTools("generate_api_docs")
                .WithInfer(true) // Enable automatic delegation to this agent
        )

        // ===================================================================
        // CONFIGURING MCP SERVERS WITH ALL TOOLS
        // ===================================================================
        // MCP (Model Context Protocol) servers provide external tools that
        // the agent can use. When you configure an MCP server, ALL tools
        // exposed by that server become available to the agent.
        //
        // There are three ways to configure MCP servers:
        //
        // METHOD 1: Simple inline configuration
        // Use WithMcpServer with command and arguments directly.
        // All tools from the MCP server are automatically available.
        //
        // .WithCustomAgent(
        //     name: "file_expert",
        //     prompt: "You are an expert at navigating and manipulating file systems.",
        //     configure: builder => builder
        //         .WithDisplayName("File System Expert")
        //         .WithDescription("Expert at file operations using MCP tools")
        //         .WithMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/home/user/projects")
        // )
        //
        // METHOD 2: Using the fluent builder for advanced configuration
        // Allows setting environment variables, working directory, etc.
        //
        // .WithCustomAgent(
        //     name: "database_expert",
        //     prompt: "You are an expert at database operations and SQL queries.",
        //     configure: builder => builder
        //         .WithDisplayName("Database Expert")
        //         .WithDescription("Expert at database operations using MCP tools")
        //         .WithMcpServer("postgres", "npx", mcpBuilder => mcpBuilder
        //             .WithArguments("-y", "@modelcontextprotocol/server-postgres")
        //             .WithEnvironment("DATABASE_URL", "postgresql://localhost:5432/mydb")
        //             .WithEnvironment("PGPASSWORD", "secret")
        //             .WithWorkingDirectory("/app"))
        // )
        //
        // METHOD 3: Using pre-built McpServerConfiguration
        // Useful when you want to reuse the same configuration across agents.
        //
        // var gitMcpConfig = McpServerConfiguration.Create(
        //     "git",
        //     "uvx",
        //     "mcp-server-git",
        //     "--repository", "/path/to/repo"
        // );
        //
        // .WithCustomAgent(
        //     name: "git_expert",
        //     prompt: "You are an expert at Git operations.",
        //     configure: builder => builder
        //         .WithDisplayName("Git Expert")
        //         .WithDescription("Expert at Git operations using MCP tools")
        //         .WithMcpServer(gitMcpConfig)
        // )
        // ===================================================================

        // Example: Sub-agent with MCP server (for file system operations)
        // Uncomment this to enable the file system expert agent
        // .WithCustomAgent(
        //     name: "file_expert",
        //     prompt: """
        //         You are an expert at navigating and manipulating file systems.
        //         You can read files, write files, create directories, and search
        //         for content across the project. Use your file system tools to
        //         help users manage their projects effectively.
        //         """,
        //     configure: builder => builder
        //         .WithDisplayName("File System Expert")
        //         .WithDescription("Expert at navigating and manipulating file systems")
        //         .WithMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/home/user/projects")
        // )

        // Example: Sub-agent with multiple MCP servers
        // An agent can have access to tools from multiple MCP servers
        // .WithCustomAgent(
        //     name: "devops_expert",
        //     prompt: """
        //         You are a DevOps expert with access to Git, Docker, and file system tools.
        //         Help users with version control, containerization, and file management.
        //         """,
        //     configure: builder => builder
        //         .WithDisplayName("DevOps Expert")
        //         .WithDescription("Expert at DevOps tasks with Git, Docker, and filesystem tools")
        //         .WithMcpServer("git", "uvx", "mcp-server-git", "--repository", ".")
        //         .WithMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", ".")
        //         .WithMcpServer("docker", "docker", "run", "-i", "--rm", "mcp/docker")
        // )
    )
);

Console.WriteLine("AI Port created with custom agents!");
Console.WriteLine();
Console.WriteLine("Available sub-agents:");
Console.WriteLine("  - code_reviewer: Code quality and security analysis");
Console.WriteLine("  - data_analyst: Statistical analysis and insights");
Console.WriteLine("  - documentation_writer: Technical documentation");
Console.WriteLine();

// Get session
var session = await port.GetSessionAsync("assistant");

// Helper method to process streaming chunks with sub-agent events
async Task ProcessStreamingResponseAsync(string prompt)
{
    await foreach (var chunk in session.SendStreamingAsync(prompt))
    {
        var timestamp = DateTime.Now;

        switch (chunk.Type)
        {
            case AgentResponseChunkType.SubagentSelected:
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"\n[{timestamp:HH:mm:ss}] SUB-AGENT SELECTED: {chunk.AgentName}");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.SubagentStarted:
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[{timestamp:HH:mm:ss}] SUB-AGENT STARTED: {chunk.AgentName}");
                Console.WriteLine($"    Display Name: {chunk.AgentDisplayName ?? "N/A"}");
                Console.WriteLine($"    Description: {chunk.AgentDescription ?? "N/A"}");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.SubagentCompleted:
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[{timestamp:HH:mm:ss}] SUB-AGENT COMPLETED: {chunk.AgentName}");
                Console.WriteLine($"    Tool Call ID: {chunk.ToolCallId}");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.SubagentFailed:
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[{timestamp:HH:mm:ss}] SUB-AGENT FAILED: {chunk.AgentName}");
                Console.WriteLine($"    Error: {chunk.Error}");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.SubagentDeselected:
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.WriteLine($"[{timestamp:HH:mm:ss}] SUB-AGENT DESELECTED");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.ToolStart:
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Console.WriteLine($"[{timestamp:HH:mm:ss}] Tool Started: {chunk.Content}");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.ToolComplete:
                Console.ForegroundColor = ConsoleColor.DarkGreen;
                Console.WriteLine($"[{timestamp:HH:mm:ss}] Tool Completed: {chunk.Content}");
                Console.ResetColor();
                break;

            case AgentResponseChunkType.Content:
                Console.Write(chunk.Content);
                break;

            case AgentResponseChunkType.Idle:
                Console.WriteLine("\n[Session Idle]");
                break;

            case AgentResponseChunkType.Error:
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[Error: {chunk.Error}]");
                Console.ResetColor();
                break;
        }
    }
}

// Demo: Tasks that demonstrate sub-agent delegation
Console.WriteLine("=== Demo: Sub-Agent Delegation ===");
Console.WriteLine(new string('=', 70));

// Demo 1: Code Review
Console.WriteLine("\n--- Demo 1: Code Review ---");
Console.WriteLine("Prompt: \"Review this Python function for issues:\"");
Console.WriteLine();

await ProcessStreamingResponseAsync("""
    Review this Python function for potential issues:
    
    def get_user(user_id):
        query = f"SELECT * FROM users WHERE id = {user_id}"
        cursor.execute(query)
        return cursor.fetchone()
    """);

Console.WriteLine();

// Demo 2: Data Analysis
Console.WriteLine("\n--- Demo 2: Data Analysis ---");
Console.WriteLine("Prompt: \"Analyze this sales data:\"");
Console.WriteLine();

await ProcessStreamingResponseAsync("""
    Analyze this quarterly sales data and provide insights:
    
    Q1: $125,000
    Q2: $142,500
    Q3: $138,200
    Q4: $186,750
    """);

Console.WriteLine();

// Demo 3: Documentation
Console.WriteLine("\n--- Demo 3: Documentation Generation ---");
Console.WriteLine("Prompt: \"Write documentation for this API endpoint:\"");
Console.WriteLine();

await ProcessStreamingResponseAsync("""
    Write API documentation for this endpoint:
    
    POST /api/v1/users
    - Creates a new user account
    - Requires: name (string), email (string), password (string)
    - Optional: phone (string), avatar_url (string)
    - Returns: user object with id, created_at
    """);

Console.WriteLine();

// Interactive mode
Console.WriteLine(new string('=', 70));
Console.WriteLine("Interactive Mode - Try delegating tasks to sub-agents!");
Console.WriteLine("Examples:");
Console.WriteLine("  - 'Review this code: [paste code]'");
Console.WriteLine("  - 'Analyze these numbers: 10, 25, 18, 42, 31'");
Console.WriteLine("  - 'Write docs for a login endpoint'");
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
    await ProcessStreamingResponseAsync(input);
    Console.WriteLine();
}

await session.DisposeAsync();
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
        return $"Current UTC time: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}";
    }
}

static string AnalyzeComplexity(string code)
{
    // Simulated complexity analysis
    var lines = code.Split('\n').Length;
    var ifCount = System.Text.RegularExpressions.Regex.Matches(code, @"\bif\b").Count;
    var loopCount = System.Text.RegularExpressions.Regex.Matches(code, @"\b(for|while|foreach)\b").Count;
    var complexity = 1 + ifCount + loopCount;

    return $$"""
        Code Complexity Analysis:
        - Lines of code: {{lines}}
        - Conditional statements: {{ifCount}}
        - Loop constructs: {{loopCount}}
        - Estimated cyclomatic complexity: {{complexity}}
        - Rating: {{(complexity <= 5 ? "Low (Good)" : complexity <= 10 ? "Medium (Acceptable)" : "High (Consider refactoring)")}}
        """;
}

static string CheckSecurityPatterns(string code)
{
    // Simulated security check
    var issues = new List<string>();

    if (code.Contains("f\"") && code.Contains("SELECT"))
        issues.Add("SQL Injection: String interpolation in SQL query detected");

    if (code.Contains("eval(") || code.Contains("exec("))
        issues.Add("Code Injection: Dynamic code execution detected");

    if (code.Contains("password") && code.Contains("print"))
        issues.Add("Information Disclosure: Potential password logging");

    if (System.Text.RegularExpressions.Regex.IsMatch(code, @"http://(?!localhost)"))
        issues.Add("Insecure Transport: Non-HTTPS URL detected");

    if (issues.Count == 0)
        return "Security Check: No common vulnerabilities detected.";

    return $"""
        Security Issues Found ({issues.Count}):
        {string.Join("\n", issues.Select((i, idx) => $"  {idx + 1}. {i}"))}

        Recommendation: Address these issues before deploying to production.
        """;
}

static string CalculateStatistics(string data)
{
    // Parse comma-separated numbers
    var numbers = data
        .Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(s => s.Trim())
        .Where(s => double.TryParse(s.Replace("$", "").Replace(",", ""), out _))
        .Select(s => double.Parse(s.Replace("$", "").Replace(",", "")))
        .ToList();

    if (numbers.Count == 0)
        return "No numeric data found to analyze.";

    var mean = numbers.Average();
    var sorted = numbers.OrderBy(x => x).ToList();
    var median = sorted.Count % 2 == 0
        ? (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2
        : sorted[sorted.Count / 2];
    var variance = numbers.Average(x => Math.Pow(x - mean, 2));
    var stdDev = Math.Sqrt(variance);
    var min = numbers.Min();
    var max = numbers.Max();
    var range = max - min;

    return $$"""
        Statistical Analysis:
        - Count: {{numbers.Count}}
        - Sum: {{numbers.Sum():N2}}
        - Mean: {{mean:N2}}
        - Median: {{median:N2}}
        - Standard Deviation: {{stdDev:N2}}
        - Variance: {{variance:N2}}
        - Min: {{min:N2}}
        - Max: {{max:N2}}
        - Range: {{range:N2}}
        """;
}

static string DetectAnomalies(string data)
{
    var numbers = data
        .Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(s => s.Trim())
        .Where(s => double.TryParse(s.Replace("$", "").Replace(",", ""), out _))
        .Select(s => double.Parse(s.Replace("$", "").Replace(",", "")))
        .ToList();

    if (numbers.Count < 3)
        return "Insufficient data for anomaly detection (need at least 3 values).";

    var mean = numbers.Average();
    var stdDev = Math.Sqrt(numbers.Average(x => Math.Pow(x - mean, 2)));
    var threshold = 2.0; // 2 standard deviations

    var anomalies = numbers
        .Select((v, i) => (Value: v, Index: i, ZScore: stdDev > 0 ? (v - mean) / stdDev : 0))
        .Where(x => Math.Abs(x.ZScore) > threshold)
        .ToList();

    if (anomalies.Count == 0)
        return $"No anomalies detected (using {threshold} standard deviation threshold).";

    return $$"""
        Anomaly Detection Results:
        - Method: Z-score (threshold: {{threshold}} standard deviations)
        - Mean: {{mean:N2}}, StdDev: {{stdDev:N2}}
        - Anomalies found: {{anomalies.Count}}
        {{string.Join("\n", anomalies.Select(a => $"  - Value {a.Value:N2} at position {a.Index + 1} (Z-score: {a.ZScore:N2})"))}}
        """;
}

static string GenerateApiDocs(string endpoint, string method, string description)
{
    return $$"""
        # API Documentation

        ## {{method}} {{endpoint}}

        {{description}}

        ### Request

        ```http
        {{method}} {{endpoint}} HTTP/1.1
        Content-Type: application/json
        Authorization: Bearer <token>
        ```

        ### Response

        ```json
        {
          "success": true,
          "data": { },
          "timestamp": "2024-01-15T10:30:00Z"
        }
        ```

        ### Error Codes

        | Code | Description |
        |------|-------------|
        | 400  | Bad Request - Invalid parameters |
        | 401  | Unauthorized - Invalid or missing token |
        | 404  | Not Found - Resource does not exist |
        | 500  | Internal Server Error |

        ---
        *Generated by Documentation Writer sub-agent*
        """;
}
