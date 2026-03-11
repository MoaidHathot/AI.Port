// Multi-Agent Chat Sample
// Demonstrates a chat interface with multiple agents, MCPs, session management,
// and two orchestration modes: separate agents (LLM-based routing) and subagents.

using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Abstractions.Sessions;
using AI.Port.Github.SDK;

// ═══════════════════════════════════════════════════════════════════════════════
// Constants & Storage Setup
// ═══════════════════════════════════════════════════════════════════════════════

const string ExitCommand = "/exit";
const string StopCommand = "/stop";

var storagePath = Path.Combine(Path.GetTempPath(), "aiport-multiagent-sessions");
Directory.CreateDirectory(storagePath);

var factory = new GitHubCopilotAIPortFactory();

// ═══════════════════════════════════════════════════════════════════════════════
// Main Program Loop
// ═══════════════════════════════════════════════════════════════════════════════

while (true)
{
    Console.Clear();
    WriteHeader("AI.Port Multi-Agent Chat");
    Console.WriteLine("  A multi-agent chat demonstrating separate agents vs subagents.");
    Console.WriteLine($"  Sessions stored at: {storagePath}");
    Console.WriteLine();
    WriteHint($"Type \"{ExitCommand}\" at any prompt to exit the program.");
    Console.WriteLine();

    // ── Step 1: Get user name ───────────────────────────────────────────────
    Console.Write("  Enter your user name: ");
    var userName = Console.ReadLine()?.Trim();

    if (IsExit(userName))
        break;

    if (string.IsNullOrWhiteSpace(userName))
    {
        WriteError("User name cannot be empty.");
        WaitForKey();
        continue;
    }

    // ── Step 2: Choose orchestration mode ───────────────────────────────────
    Console.WriteLine();
    Console.WriteLine("  Select orchestration mode:");
    Console.WriteLine("    [1] Separate Agents  - Independent agents with LLM-based routing");
    Console.WriteLine("    [2] Subagents        - Agents as subagents of a main orchestrator");
    Console.Write("  Choice (1 or 2): ");
    var modeInput = Console.ReadLine()?.Trim();

    if (IsExit(modeInput))
        break;

    if (modeInput is not ("1" or "2"))
    {
        WriteError("Invalid choice. Please enter 1 or 2.");
        WaitForKey();
        continue;
    }

    var useSeparateAgents = modeInput == "1";
    var modeName = useSeparateAgents ? "Separate Agents" : "Subagents";

    Console.WriteLine();
    WriteSeparator();
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  Mode: {modeName} | User: {userName}");
    Console.ResetColor();
    WriteSeparator();

    // ── Step 3: Create AI Port based on selected mode ───────────────────────
    await using var port = useSeparateAgents
        ? await CreateSeparateAgentsPortAsync(factory, storagePath)
        : await CreateSubagentsPortAsync(factory, storagePath);

    // ── Step 4: Session management loop ─────────────────────────────────────
    var sessionLoopActive = true;
    while (sessionLoopActive)
    {
        Console.WriteLine();
        WriteHeader("Session Menu");
        Console.WriteLine("    [1] Create a new session");
        Console.WriteLine("    [2] Search and load an existing session");
        Console.WriteLine("    [3] Continue from last session");
        Console.WriteLine("    [4] Delete sessions");
        Console.Write("  Choice: ");
        var sessionChoice = Console.ReadLine()?.Trim();

        if (IsExit(sessionChoice))
        {
            sessionLoopActive = false;
            break;
        }

        if (IsStop(sessionChoice))
            break;

        string mainAgentName = useSeparateAgents ? "router" : "orchestrator";
        IAgentSession? session = null;

        switch (sessionChoice)
        {
            case "1":
                session = await CreateNewSessionAsync(port, mainAgentName, userName);
                break;

            case "2":
                session = await SearchAndLoadSessionAsync(port, mainAgentName, userName);
                break;

            case "3":
                session = await ContinueLastSessionAsync(port, mainAgentName, userName);
                break;

            case "4":
                await DeleteSessionsMenuAsync(port, mainAgentName, userName);
                continue;

            default:
                WriteError("Invalid choice.");
                continue;
        }

        if (session is null)
            continue;

        // ── Step 5: Chat loop ───────────────────────────────────────────────
        Console.WriteLine();
        WriteSeparator();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  Session: {session.SessionId}");
        Console.WriteLine($"  Title:   {session.Title ?? "(untitled)"}");
        Console.ResetColor();
        WriteSeparator();
        WriteHint($"Type \"{StopCommand}\" to return to session menu, \"{ExitCommand}\" to quit.");
        Console.WriteLine();

        if (useSeparateAgents)
            await RunSeparateAgentsChatLoopAsync(port, session, userName);
        else
            await RunSubagentsChatLoopAsync(session);

        // Note: Do NOT dispose the session here. The port's internal session cache
        // retains a reference to it, so disposing would cause ObjectDisposedException
        // if the same session is loaded again. The port disposes all sessions when
        // it is itself disposed (via await using).
    }
}

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("  Goodbye!");
Console.ResetColor();
Console.WriteLine();
return;

// ═══════════════════════════════════════════════════════════════════════════════
// Port Creation: Separate Agents Mode
// ═══════════════════════════════════════════════════════════════════════════════

async Task<IAIPort> CreateSeparateAgentsPortAsync(IAIPortFactory portFactory, string storage)
{
    return await portFactory.CreateAsync(config => config
        .UseGitHubAuthentication()
        .WithJsonFileSessionStorage(storage)

        // ─── All Tools (registered at port level, scoped per agent below) ───
        .AddTool(GetCurrentTime, "get_current_time",
            "Gets the current date and time")
        .AddTool(SearchWeb, "search_web",
            "Searches the web for information on a topic")
        .AddTool(AnalyzeCode, "analyze_code",
            "Analyzes code for complexity, patterns, and potential issues")
        .AddTool(FormatCode, "format_code",
            "Formats and prettifies code snippets")
        .AddTool(CalculateStatistics, "calculate_stats",
            "Calculates statistical measures for comma-separated numeric data")
        .AddTool(DetectTrends, "detect_trends",
            "Detects trends and patterns in time-series data")
        .AddTool(GenerateOutline, "generate_outline",
            "Generates a structured outline for a given topic or story")
        .AddTool(SuggestTitles, "suggest_titles",
            "Suggests creative titles for a piece of content")

        // ─── MCP Servers (shared across all agents) ────────────────────────
        // METHOD 1: Filesystem MCP server
        // .AddMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/workspace")
        //
        // METHOD 2: Git MCP server with builder
        // .AddMcpServer("git", "uvx", builder => builder
        //     .WithArguments("mcp-server-git", "--repository", ".")
        //     .WithWorkingDirectory("/workspace"))
        //
        // METHOD 3: From a JSON config file (e.g., claude_desktop_config.json)
        // .AddMcpServersFromFile("mcp-servers.json")

        // ─── Router Agent (decides which specialist to invoke) ─────────────
        .AddAgent("router", agent => agent
            .WithModel("gpt-4.1")
            .WithSystemMessage("""
                You are a routing agent. Your ONLY job is to decide which specialist
                agent should handle the user's request.

                Available agents:
                - code_assistant: Expert in programming, debugging, code review, and software architecture.
                - data_analyst: Expert in data analysis, statistics, visualization, and data science.
                - creative_writer: Expert in creative writing, storytelling, copywriting, and content creation.

                RULES:
                - Respond with ONLY the agent name (e.g., "code_assistant").
                - Do NOT respond with anything else. No explanations, no punctuation, no extra text.
                - If the request is ambiguous, pick the most relevant agent.
                - If the request is a general greeting or doesn't fit any agent, respond with "code_assistant".
                """)
            .WithAvailableTools() // Router needs no tools
        )

        // ─── Code Assistant Agent ──────────────────────────────────────────
        .AddAgent("code_assistant", agent => agent
            .WithModel("claude-sonnet-4")
            .WithStreaming()
            .WithSystemMessage("""
                You are an expert software engineer and code assistant. You help with:
                - Writing, reviewing, and debugging code in any language
                - Software architecture and design patterns
                - Performance optimization
                - Best practices and coding standards

                Be precise, use code examples, and explain your reasoning.
                """)
            .WithAvailableTools("analyze_code", "format_code", "get_current_time", "search_web")
            // Agent-specific MCP server:
            // .WithMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/workspace")
        )

        // ─── Data Analyst Agent ────────────────────────────────────────────
        .AddAgent("data_analyst", agent => agent
            .WithModel("claude-sonnet-4")
            .WithStreaming()
            .WithSystemMessage("""
                You are an expert data analyst. You help with:
                - Statistical analysis and hypothesis testing
                - Data visualization recommendations
                - Trend identification and forecasting
                - Data cleaning and transformation strategies

                Always explain your methodology and provide actionable insights.
                """)
            .WithAvailableTools("calculate_stats", "detect_trends", "get_current_time", "search_web")
            // Agent-specific MCP server:
            // .WithMcpServer("database", "npx", builder => builder
            //     .WithArguments("-y", "@modelcontextprotocol/server-postgres")
            //     .WithEnvironment("DATABASE_URL", "postgresql://localhost:5432/analytics"))
        )

        // ─── Creative Writer Agent ─────────────────────────────────────────
        .AddAgent("creative_writer", agent => agent
            .WithModel("claude-sonnet-4")
            .WithStreaming()
            .WithSystemMessage("""
                You are an expert creative writer. You help with:
                - Storytelling and narrative craft
                - Copywriting and marketing content
                - Poetry and creative expression
                - Content strategy and tone of voice

                Be imaginative, engaging, and adapt your style to the user's needs.
                """)
            .WithAvailableTools("generate_outline", "suggest_titles", "get_current_time", "search_web")
        )
    );
}

// ═══════════════════════════════════════════════════════════════════════════════
// Port Creation: Subagents Mode
// ═══════════════════════════════════════════════════════════════════════════════

async Task<IAIPort> CreateSubagentsPortAsync(IAIPortFactory portFactory, string storage)
{
    return await portFactory.CreateAsync(config => config
        .UseGitHubAuthentication()
        .WithJsonFileSessionStorage(storage)

        // ─── Shared Tools ──────────────────────────────────────────────────
        .AddTool(GetCurrentTime, "get_current_time",
            "Gets the current date and time")
        .AddTool(SearchWeb, "search_web",
            "Searches the web for information on a topic")
        .AddTool(AnalyzeCode, "analyze_code",
            "Analyzes code for complexity, patterns, and potential issues")
        .AddTool(FormatCode, "format_code",
            "Formats and prettifies code snippets")
        .AddTool(CalculateStatistics, "calculate_stats",
            "Calculates statistical measures for comma-separated numeric data")
        .AddTool(DetectTrends, "detect_trends",
            "Detects trends and patterns in time-series data")
        .AddTool(GenerateOutline, "generate_outline",
            "Generates a structured outline for a given topic or story")
        .AddTool(SuggestTitles, "suggest_titles",
            "Suggests creative titles for a piece of content")

        // ─── MCP Servers (available to all subagents) ──────────────────────
        // .AddMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/workspace")
        // .AddMcpServer("git", "uvx", builder => builder
        //     .WithArguments("mcp-server-git", "--repository", ".")
        //     .WithWorkingDirectory("/workspace"))

        // ─── Orchestrator Agent with Subagents ─────────────────────────────
        .AddAgent("orchestrator", agent => agent
            .WithModel("gpt-4.1")
            .WithStreaming()
            .WithSystemMessage("""
                You are an orchestrating assistant with access to specialized subagents.
                When a task matches a subagent's expertise, delegate to the appropriate one.
                When combining expertise is needed, coordinate between subagents.

                Available subagents:
                - code_assistant: Programming, debugging, code review, software architecture
                - data_analyst: Data analysis, statistics, visualization, data science
                - creative_writer: Creative writing, storytelling, copywriting, content creation

                Always explain which subagent you're delegating to and why.
                """)

            // ─── Code Assistant Subagent ────────────────────────────────────
            .WithCustomAgent(
                name: "code_assistant",
                prompt: """
                    You are an expert software engineer and code assistant. You help with:
                    - Writing, reviewing, and debugging code in any language
                    - Software architecture and design patterns
                    - Performance optimization
                    - Best practices and coding standards

                    Be precise, use code examples, and explain your reasoning.
                    """,
                configure: builder => builder
                    .WithDisplayName("Code Assistant")
                    .WithDescription("Expert in programming, debugging, code review, and software architecture")
                    .WithTools("analyze_code", "format_code", "get_current_time", "search_web")
                    // Subagent-specific MCP server:
                    // .WithMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/workspace")
            )

            // ─── Data Analyst Subagent ──────────────────────────────────────
            .WithCustomAgent(
                name: "data_analyst",
                prompt: """
                    You are an expert data analyst. You help with:
                    - Statistical analysis and hypothesis testing
                    - Data visualization recommendations
                    - Trend identification and forecasting
                    - Data cleaning and transformation strategies

                    Always explain your methodology and provide actionable insights.
                    """,
                configure: builder => builder
                    .WithDisplayName("Data Analyst")
                    .WithDescription("Expert in data analysis, statistics, visualization, and data science")
                    .WithTools("calculate_stats", "detect_trends", "get_current_time", "search_web")
                    // .WithMcpServer("database", "npx", builder => builder
                    //     .WithArguments("-y", "@modelcontextprotocol/server-postgres")
                    //     .WithEnvironment("DATABASE_URL", "postgresql://localhost:5432/analytics"))
            )

            // ─── Creative Writer Subagent ───────────────────────────────────
            .WithCustomAgent(
                name: "creative_writer",
                prompt: """
                    You are an expert creative writer. You help with:
                    - Storytelling and narrative craft
                    - Copywriting and marketing content
                    - Poetry and creative expression
                    - Content strategy and tone of voice

                    Be imaginative, engaging, and adapt your style to the user's needs.
                    """,
                configure: builder => builder
                    .WithDisplayName("Creative Writer")
                    .WithDescription("Expert in creative writing, storytelling, copywriting, and content creation")
                    .WithTools("generate_outline", "suggest_titles", "get_current_time", "search_web")
            )
        )
    );
}

// ═══════════════════════════════════════════════════════════════════════════════
// Chat Loop: Separate Agents Mode (with LLM routing)
// ═══════════════════════════════════════════════════════════════════════════════

async Task RunSeparateAgentsChatLoopAsync(IAIPort port, IAgentSession routerSession, string user)
{
    // Track per-agent sessions keyed by agent name
    var agentSessions = new Dictionary<string, IAgentSession>();
    var validAgents = new HashSet<string> { "code_assistant", "data_analyst", "creative_writer" };

    try
    {
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"  {user}: ");
            Console.ResetColor();
            var input = Console.ReadLine()?.Trim();

            if (IsExit(input))
                Environment.Exit(0);

            if (IsStop(input))
                return;

            if (string.IsNullOrWhiteSpace(input))
                continue;

            // Step 1: Ask the router which agent to use
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write("  [Routing");
            Console.ResetColor();

            var routerResponse = await routerSession.SendAsync(input);
            var targetAgent = routerResponse.Content.Trim().ToLowerInvariant()
                .Replace("\"", "").Replace(".", "");

            if (!validAgents.Contains(targetAgent))
                targetAgent = "code_assistant"; // Fallback

            var agentColor = GetAgentColor(targetAgent);
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write(" -> ");
            Console.ForegroundColor = agentColor;
            Console.Write(targetAgent);
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("]");
            Console.ResetColor();

            // Step 2: Get or create a session for the target agent
            if (!agentSessions.TryGetValue(targetAgent, out var agentSession))
            {
                agentSession = await port.GetSessionAsync(targetAgent, new SessionCreateOptions
                {
                    ResourceId = user,
                    Title = $"{user}'s {FormatAgentName(targetAgent)} session"
                });
                agentSessions[targetAgent] = agentSession;
            }

            // Step 3: Send the user's prompt to the target agent
            Console.Write("  ");
            Console.ForegroundColor = agentColor;
            Console.Write($"[{FormatAgentName(targetAgent)}] ");
            Console.ResetColor();

            await foreach (var chunk in agentSession.SendStreamingAsync(input))
            {
                WriteChunk(chunk, targetAgent);
            }
            Console.WriteLine();
        }
    }
    finally
    {
        foreach (var session in agentSessions.Values)
        {
            await session.DisposeAsync();
        }
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// Chat Loop: Subagents Mode
// ═══════════════════════════════════════════════════════════════════════════════

async Task RunSubagentsChatLoopAsync(IAgentSession session)
{
    string? currentSubagent = null;

    while (true)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write($"  You: ");
        Console.ResetColor();
        var input = Console.ReadLine()?.Trim();

        if (IsExit(input))
            Environment.Exit(0);

        if (IsStop(input))
            return;

        if (string.IsNullOrWhiteSpace(input))
            continue;

        Console.Write("  ");
        await foreach (var chunk in session.SendStreamingAsync(input))
        {
            switch (chunk.Type)
            {
                case AgentResponseChunkType.SubagentSelected:
                    currentSubagent = chunk.AgentName;
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write("[-> ");
                    Console.ForegroundColor = GetAgentColor(currentSubagent);
                    Console.Write(chunk.AgentDisplayName ?? chunk.AgentName);
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine("]");
                    Console.Write("  ");
                    Console.ResetColor();
                    break;

                case AgentResponseChunkType.SubagentStarted:
                    currentSubagent = chunk.AgentName;
                    break;

                case AgentResponseChunkType.SubagentCompleted:
                    Console.WriteLine();
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write($"  [<- {chunk.AgentDisplayName ?? chunk.AgentName} done]");
                    Console.ResetColor();
                    currentSubagent = null;
                    break;

                case AgentResponseChunkType.SubagentFailed:
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.Write($"\n  [! {chunk.AgentName} failed: {chunk.Error}]");
                    Console.ResetColor();
                    currentSubagent = null;
                    break;

                case AgentResponseChunkType.SubagentDeselected:
                    currentSubagent = null;
                    break;

                default:
                    WriteChunk(chunk, currentSubagent);
                    break;
            }
        }
        Console.WriteLine();
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// Session Management Helpers
// ═══════════════════════════════════════════════════════════════════════════════

async Task<IAgentSession?> CreateNewSessionAsync(IAIPort port, string agentName, string user)
{
    Console.Write("  Enter session title (or press Enter for default): ");
    var title = Console.ReadLine()?.Trim();

    if (IsExit(title))
    {
        Environment.Exit(0);
        return null;
    }

    if (string.IsNullOrWhiteSpace(title))
        title = $"{user}'s chat - {DateTime.Now:yyyy-MM-dd HH:mm}";

    var session = await port.GetSessionAsync(agentName, new SessionCreateOptions
    {
        ResourceId = user,
        Title = title,
        Metadata = new Dictionary<string, object>
        {
            ["createdBy"] = user,
            ["mode"] = agentName == "router" ? "separate" : "subagents"
        }
    });

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  Created session: {session.SessionId}");
    Console.ResetColor();
    return session;
}

async Task<IAgentSession?> SearchAndLoadSessionAsync(IAIPort port, string agentName, string user)
{
    var listResult = await port.ListSessionsAsync(agentName, new SessionListOptions
    {
        ResourceId = user,
        SortOrder = SessionSortOrder.UpdatedDescending
    });

    if (listResult.Sessions.Count == 0)
    {
        WriteError("No sessions found for this user.");
        return null;
    }

    Console.WriteLine();
    Console.WriteLine("  Available sessions:");
    WriteSeparator();

    for (var i = 0; i < listResult.Sessions.Count; i++)
    {
        var info = listResult.Sessions[i];
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write($"    [{i + 1}] ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write(info.Title ?? "(untitled)");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  ({info.MessageCount} messages, updated {info.UpdatedAt:yyyy-MM-dd HH:mm})");
        Console.ResetColor();
    }

    WriteSeparator();
    Console.Write("  Select session number: ");
    var input = Console.ReadLine()?.Trim();

    if (IsExit(input))
    {
        Environment.Exit(0);
        return null;
    }

    if (!int.TryParse(input, out var index) || index < 1 || index > listResult.Sessions.Count)
    {
        WriteError("Invalid selection.");
        return null;
    }

    var selected = listResult.Sessions[index - 1];
    var session = await port.GetSessionAsync(agentName, selected.SessionId);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  Loaded session: {selected.Title ?? selected.SessionId}");
    Console.ResetColor();

    // Show recent history
    var history = await session.GetHistoryAsync(new HistoryOptions { PerPage = 6 });
    if (history.Messages.Count > 0)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  Recent history:");
        foreach (var msg in history.Messages)
        {
            var roleLabel = msg.Role == SessionMessageRole.User ? "You" : "Agent";
            Console.WriteLine($"    [{roleLabel}] {Truncate(msg.Content, 70)}");
        }
        Console.ResetColor();
    }

    return session;
}

async Task<IAgentSession?> ContinueLastSessionAsync(IAIPort port, string agentName, string user)
{
    var listResult = await port.ListSessionsAsync(agentName, new SessionListOptions
    {
        ResourceId = user,
        SortOrder = SessionSortOrder.UpdatedDescending,
        PerPage = 1
    });

    if (listResult.Sessions.Count == 0)
    {
        WriteError("No previous sessions found. Creating a new one...");
        return await CreateNewSessionAsync(port, agentName, user);
    }

    var latest = listResult.Sessions[0];
    var session = await port.GetSessionAsync(agentName, latest.SessionId);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  Continuing session: {latest.Title ?? latest.SessionId}");
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine($"  ({latest.MessageCount} messages, last updated {latest.UpdatedAt:yyyy-MM-dd HH:mm})");
    Console.ResetColor();

    return session;
}

async Task DeleteSessionsMenuAsync(IAIPort port, string agentName, string user)
{
    var listResult = await port.ListSessionsAsync(agentName, new SessionListOptions
    {
        ResourceId = user,
        SortOrder = SessionSortOrder.UpdatedDescending
    });

    if (listResult.Sessions.Count == 0)
    {
        WriteError("No sessions to delete.");
        return;
    }

    Console.WriteLine();
    Console.WriteLine("  Sessions available for deletion:");
    WriteSeparator();

    for (var i = 0; i < listResult.Sessions.Count; i++)
    {
        var info = listResult.Sessions[i];
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write($"    [{i + 1}] ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write(info.Title ?? "(untitled)");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  ({info.MessageCount} msgs)");
        Console.ResetColor();
    }

    WriteSeparator();
    Console.WriteLine("  Enter numbers to delete (comma-separated), 'all' to delete all, or press Enter to cancel:");
    Console.Write("  > ");
    var input = Console.ReadLine()?.Trim();

    if (string.IsNullOrWhiteSpace(input) || IsStop(input))
        return;

    if (IsExit(input))
        Environment.Exit(0);

    IEnumerable<SessionInfo> toDelete;

    if (input.Equals("all", StringComparison.OrdinalIgnoreCase))
    {
        toDelete = listResult.Sessions;
    }
    else
    {
        var indices = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var idx) ? idx : -1)
            .Where(idx => idx >= 1 && idx <= listResult.Sessions.Count)
            .Select(idx => idx - 1)
            .Distinct()
            .ToList();

        toDelete = indices.Select(i => listResult.Sessions[i]);
    }

    var count = 0;
    foreach (var session in toDelete)
    {
        await port.DeleteSessionAsync(session.SessionId);
        count++;
    }

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  Deleted {count} session(s).");
    Console.ResetColor();
}

// ═══════════════════════════════════════════════════════════════════════════════
// Streaming Chunk Rendering
// ═══════════════════════════════════════════════════════════════════════════════

void WriteChunk(AgentResponseChunk chunk, string? agentContext = null)
{
    switch (chunk.Type)
    {
        case AgentResponseChunkType.Content:
            Console.ForegroundColor = agentContext is not null
                ? GetAgentColor(agentContext)
                : ConsoleColor.White;
            Console.Write(chunk.Content);
            Console.ResetColor();
            break;

        case AgentResponseChunkType.Reasoning:
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write(chunk.Content);
            Console.ResetColor();
            break;

        case AgentResponseChunkType.ToolStart:
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.Write($"\n  [> {chunk.Content}]");
            Console.ResetColor();
            break;

        case AgentResponseChunkType.ToolComplete:
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.Write($"\n  [< {chunk.Content}]");
            Console.ResetColor();
            break;

        case AgentResponseChunkType.Error:
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write($"\n  [Error: {chunk.Error}]");
            Console.ResetColor();
            break;

        case AgentResponseChunkType.Idle:
            break;
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// Tool Implementations (Simulated)
// ═══════════════════════════════════════════════════════════════════════════════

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

static string SearchWeb(string query)
{
    return $"""
        Web search results for "{query}":

        1. [Wikipedia] Overview article about {query}
           Summary: A comprehensive overview covering key concepts and history.
           URL: https://en.wikipedia.org/wiki/{query.Replace(" ", "_")}

        2. [Stack Overflow] Common questions about {query}
           Summary: Community answers to frequently asked questions.
           URL: https://stackoverflow.com/search?q={Uri.EscapeDataString(query)}

        3. [Documentation] Official docs for {query}
           Summary: Official reference documentation and guides.

        Note: These are simulated search results for demonstration purposes.
        """;
}

static string AnalyzeCode(string code)
{
    var lines = code.Split('\n').Length;
    var ifCount = System.Text.RegularExpressions.Regex.Matches(code, @"\bif\b").Count;
    var loopCount = System.Text.RegularExpressions.Regex.Matches(code, @"\b(for|while|foreach)\b").Count;
    var funcCount = System.Text.RegularExpressions.Regex.Matches(code, @"\b(function|def|func|void|static|public|private)\b").Count;
    var complexity = 1 + ifCount + loopCount;

    return $$"""
        Code Analysis:
        - Lines: {{lines}}
        - Functions/Methods: {{funcCount}}
        - Conditionals: {{ifCount}}
        - Loops: {{loopCount}}
        - Cyclomatic Complexity: {{complexity}} ({{(complexity <= 5 ? "Low" : complexity <= 10 ? "Medium" : "High")}})
        - Estimated Maintainability: {{(complexity <= 5 ? "Good" : complexity <= 10 ? "Fair" : "Needs refactoring")}}
        """;
}

static string FormatCode(string code, string language = "unknown")
{
    // Simulated code formatting
    var trimmed = string.Join("\n",
        code.Split('\n').Select(line => line.TrimEnd()));
    return $"""
        Formatted code ({language}):
        ---
        {trimmed}
        ---
        Applied: trailing whitespace removal, consistent line endings.
        """;
}

static string CalculateStatistics(string data)
{
    var numbers = data
        .Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(s => s.Trim())
        .Where(s => double.TryParse(s.Replace("$", "").Replace(",", ""), out _))
        .Select(s => double.Parse(s.Replace("$", "").Replace(",", "")))
        .ToList();

    if (numbers.Count == 0)
        return "No numeric data found.";

    var mean = numbers.Average();
    var sorted = numbers.OrderBy(x => x).ToList();
    var median = sorted.Count % 2 == 0
        ? (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2
        : sorted[sorted.Count / 2];
    var stdDev = Math.Sqrt(numbers.Average(x => Math.Pow(x - mean, 2)));

    return $$"""
        Statistics (n={{numbers.Count}}):
        - Mean: {{mean:N2}}
        - Median: {{median:N2}}
        - Std Dev: {{stdDev:N2}}
        - Min: {{numbers.Min():N2}}
        - Max: {{numbers.Max():N2}}
        - Range: {{numbers.Max() - numbers.Min():N2}}
        - Sum: {{numbers.Sum():N2}}
        """;
}

static string DetectTrends(string data)
{
    var values = data
        .Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(s => s.Trim())
        .Where(s => double.TryParse(s, out _))
        .Select(s => double.Parse(s))
        .ToList();

    if (values.Count < 2)
        return "Need at least 2 data points to detect trends.";

    var diffs = values.Zip(values.Skip(1), (a, b) => b - a).ToList();
    var avgChange = diffs.Average();
    var positiveChanges = diffs.Count(d => d > 0);
    var negativeChanges = diffs.Count(d => d < 0);

    var trend = avgChange > 0 ? "Upward" : avgChange < 0 ? "Downward" : "Flat";

    return $$"""
        Trend Analysis ({{values.Count}} points):
        - Overall Trend: {{trend}}
        - Average Change: {{avgChange:N2}}
        - Positive Changes: {{positiveChanges}} / {{diffs.Count}}
        - Negative Changes: {{negativeChanges}} / {{diffs.Count}}
        - First Value: {{values.First():N2}}
        - Last Value: {{values.Last():N2}}
        - Total Change: {{values.Last() - values.First():N2}} ({{(values.Last() - values.First()) / values.First() * 100:N1}}%)
        """;
}

static string GenerateOutline(string topic, string type = "article")
{
    return $"""
        Outline for "{topic}" ({type}):

        I. Introduction
           A. Hook / attention grabber
           B. Context and relevance
           C. Thesis / central idea

        II. Background & Context
           A. Historical overview of {topic}
           B. Key terminology
           C. Current landscape

        III. Main Point 1
           A. Supporting evidence
           B. Example or case study
           C. Analysis

        IV. Main Point 2
           A. Supporting evidence
           B. Expert perspectives
           C. Data and statistics

        V. Main Point 3
           A. Practical applications
           B. Real-world implications
           C. Future outlook

        VI. Conclusion
           A. Summary of key points
           B. Call to action
           C. Final thought
        """;
}

static string SuggestTitles(string topic, int count = 5)
{
    return $"""
        Title suggestions for "{topic}":

        1. "The Definitive Guide to {topic}"
        2. "Beyond the Basics: Mastering {topic}"
        3. "{topic}: What Everyone Gets Wrong"
        4. "Unlocking the Power of {topic}"
        5. "The Future of {topic}: Trends and Predictions"

        Tips: Pick a title that creates curiosity while being specific.
        """;
}

// ═══════════════════════════════════════════════════════════════════════════════
// Console UI Helpers
// ═══════════════════════════════════════════════════════════════════════════════

static bool IsExit(string? input) =>
    input is not null && input.Equals(ExitCommand, StringComparison.OrdinalIgnoreCase);

static bool IsStop(string? input) =>
    input is not null && input.Equals(StopCommand, StringComparison.OrdinalIgnoreCase);

static void WriteHeader(string text)
{
    Console.ForegroundColor = ConsoleColor.White;
    Console.BackgroundColor = ConsoleColor.DarkBlue;
    Console.WriteLine($" {text.PadRight(68)} ");
    Console.ResetColor();
    Console.WriteLine();
}

static void WriteSeparator()
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine($"  {new string('-', 66)}");
    Console.ResetColor();
}

static void WriteHint(string text)
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine($"  {text}");
    Console.ResetColor();
}

static void WriteError(string text)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"  [!] {text}");
    Console.ResetColor();
}

static void WaitForKey()
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.Write("  Press any key to continue...");
    Console.ResetColor();
    Console.ReadKey(true);
}

static ConsoleColor GetAgentColor(string? agentName) => agentName switch
{
    "code_assistant" => ConsoleColor.Cyan,
    "data_analyst" => ConsoleColor.Magenta,
    "creative_writer" => ConsoleColor.Yellow,
    "orchestrator" => ConsoleColor.White,
    "router" => ConsoleColor.DarkGray,
    _ => ConsoleColor.White
};

static string FormatAgentName(string agentName) => agentName switch
{
    "code_assistant" => "Code Assistant",
    "data_analyst" => "Data Analyst",
    "creative_writer" => "Creative Writer",
    _ => agentName
};

static string Truncate(string text, int maxLength)
{
    if (string.IsNullOrEmpty(text)) return "";
    var singleLine = text.ReplaceLineEndings(" ");
    return singleLine.Length <= maxLength ? singleLine : singleLine[..maxLength] + "...";
}
