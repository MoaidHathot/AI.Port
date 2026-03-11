# AI.Port

AI.Port is an abstraction layer for building AI Agents in .NET. It provides a clean, fluent API that allows developers to create AI agents without worrying about the underlying implementation details. The goal is to make it easy to build efficient, maintainable, and scalable AI agents while allowing the underlying provider to be swapped out with minimal code changes.

## Features

- **Fluent Configuration API** - Build configurations using intuitive, chainable methods
- **Multiple Authentication Modes** - GitHub Copilot, OpenAI, Azure OpenAI, Anthropic, or bring-your-own-key
- **Agent Management** - Configure multiple agents with different models, tools, and behaviors
- **Streaming Support** - Real-time streaming responses with typed chunks
- **Tool Integration** - AI Functions and MCP (Model Context Protocol) servers
- **Session Management** - Persistent sessions with history and resumption support
- **Pluggable Session Storage** - In-memory, JSON file, or custom backends (Redis, SQL, etc.)
- **Session Search** - Keyword search with extensible interface for semantic search
- **Message Pagination** - Filter and paginate history by date, role, or custom criteria
- **Infinite Sessions** - Automatic context compaction for long-running conversations
- **Lifecycle Hooks** - Intercept and modify behavior at key points in the agent lifecycle
- **Tool Execution Tracking** - Correlate tool start/complete events with unique execution IDs

## Installation

```bash
# Install the abstractions package
dotnet add package AI.Port.Abstractions

# Install the GitHub Copilot SDK implementation
dotnet add package AI.Port.Github.SDK
```

## Quick Start

### Basic Usage

```csharp
using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;

// Create the factory
var factory = new GitHubCopilotAIPortFactory();

// Create an AI Port with configuration
await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()
    .AddAgent("assistant", agent => agent
        .WithModel("gpt-4o")
        .WithStreaming()
    )
);

// Invoke the agent
var response = await port.InvokeAsync("assistant", "Hello, how can you help me?");
Console.WriteLine(response.Content);
```

### Streaming Responses

```csharp
await foreach (var chunk in port.InvokeStreamingAsync("assistant", "Write a poem about coding"))
{
    switch (chunk.Type)
    {
        case AgentResponseChunkType.Content:
            Console.Write(chunk.Content);
            break;
        case AgentResponseChunkType.Reasoning:
            Console.WriteLine($"[Thinking: {chunk.Content}]");
            break;
        case AgentResponseChunkType.ToolStart:
            Console.WriteLine($"[Tool started: {chunk.Content}, ExecutionId: {chunk.ExecutionId}]");
            break;
        case AgentResponseChunkType.ToolComplete:
            Console.WriteLine($"[Tool completed: {chunk.Content}, ExecutionId: {chunk.ExecutionId}]");
            break;
    }
}
```

## Configuration

### Authentication

AI.Port supports multiple authentication modes:

```csharp
// GitHub Copilot (logged-in user)
config.UseGitHubAuthentication()

// GitHub Copilot with token
config.UseGitHubAuthentication("ghp_your_token_here")

// OpenAI directly
config.UseOpenAI("sk-your-api-key")

// Azure OpenAI
config.UseAzureOpenAI("https://your-resource.openai.azure.com", "your-api-key")

// Anthropic
config.UseAnthropic("your-api-key")

// Custom provider
config.UseCustomProvider("custom", "https://api.example.com", "your-api-key")
```

### Agent Configuration

Configure agents with fine-grained control:

```csharp
config.AddAgent("coding-assistant", agent => agent
    // Model selection
    .WithModel("claude-sonnet-4")
    
    // Reasoning effort: "low", "medium", "high", "xhigh"
    .WithReasoningEffort("high")
    
    // Enable streaming
    .WithStreaming()
    
    // Auto-invoke control
    .WithAutoInvoke(true)
    
    // System message (appended to default)
    .WithSystemMessage("You are an expert C# developer.")
    
    // Or replace the entire system message (removes guardrails)
    .WithReplacedSystemMessage("Custom system prompt here")
    
    // Tool access control
    .WithAvailableTools("read_file", "write_file", "execute_command")
    .WithExcludedTools("dangerous_tool")
    
    // Infinite sessions for long conversations
    .WithInfiniteSessions(
        enabled: true,
        backgroundThreshold: 0.80,
        exhaustionThreshold: 0.95
    )
    
    // User input handler (enables ask_user tool)
    .WithUserInputHandler(async request =>
    {
        Console.WriteLine($"Agent asks: {request.Question}");
        var answer = Console.ReadLine();
        return new UserInputResponse { Response = answer };
    })
);
```

### Tools

#### AI Functions

Define tools using delegates:

```csharp
// Simple function
config.AddTool(
    (string query) => $"Search results for: {query}",
    "search",
    "Searches the web for information"
);

// Async function with complex parameters
config.AddTool(
    async (string path, string content) =>
    {
        await File.WriteAllTextAsync(path, content);
        return $"File written to {path}";
    },
    "write_file",
    "Writes content to a file"
);
```

#### MCP Servers

Configure MCP (Model Context Protocol) servers:

```csharp
// Simple MCP server
config.AddMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/path/to/workspace");

// MCP server with full configuration
config.AddMcpServer("database", "node", builder => builder
    .WithArguments("mcp-server.js")
    .WithWorkingDirectory("/app/servers")
    .WithEnvironment("DB_HOST", "localhost")
    .WithEnvironment("DB_PORT", "5432")
);

// Load MCP servers from JSON file
config.AddMcpServersFromFile("mcp-servers.json");

// Load MCP servers from JSON string
config.AddMcpServersFromJson("""
{
    "mcpServers": {
        "filesystem": {
            "command": "npx",
            "args": ["-y", "@modelcontextprotocol/server-filesystem", "/workspace"]
        }
    }
}
""");
```

### Global Settings

```csharp
config
    .UseGitHubAuthentication()
    .WithGlobalAutoInvoke(true)  // Enable auto-invoke for all agents
    .AddAgent("agent1", agent => agent.WithModel("gpt-4o"))
    .AddAgent("agent2", agent => agent.WithModel("claude-sonnet-4"));
```

## Sessions

### Creating and Using Sessions

```csharp
// Get or create a session
var session = await port.GetSessionAsync("assistant");

// Send messages within the session
var response1 = await session.SendAsync("What is the capital of France?");
Console.WriteLine(response1.Content);

var response2 = await session.SendAsync("What's the population?");
Console.WriteLine(response2.Content);  // Remembers context from previous message

// Get session history
var history = await session.GetHistoryAsync();
foreach (var message in history)
{
    Console.WriteLine($"{message.Role}: {message.Content}");
}

// Dispose when done
await session.DisposeAsync();
```

### Resuming Sessions

```csharp
// Save the session ID
var sessionId = session.SessionId;

// Later, resume the session
var resumedSession = await port.GetSessionAsync("assistant", sessionId);
```

### Streaming with Sessions

```csharp
await foreach (var chunk in session.SendStreamingAsync("Explain quantum computing"))
{
    Console.Write(chunk.Content);
}
```

### Advanced Session Management

AI.Port provides comprehensive session management with pluggable storage, search, and filtering capabilities.

#### Configuring Session Storage

```csharp
using AI.Port.Abstractions.Storage;

// In-memory storage (default, for development/testing)
config.WithSessionStorage(new InMemorySessionStorage());

// JSON file storage (persistent)
config.WithSessionStorage(new JsonFileSessionStorage("./sessions"));
```

#### Listing Sessions

```csharp
// List all sessions for an agent
var result = await port.ListSessionsAsync("assistant");
foreach (var session in result.Sessions)
{
    Console.WriteLine($"{session.Title} - {session.MessageCount} messages");
}

// Filter by resource ID (e.g., user ID)
var userSessions = await port.ListSessionsAsync("assistant", new SessionListOptions
{
    ResourceId = "user-123"
});

// Pagination
var pagedResult = await port.ListSessionsAsync("assistant", new SessionListOptions
{
    Page = 0,
    PerPage = 10,
    SortOrder = SessionSortOrder.UpdatedDescending
});

Console.WriteLine($"Showing {pagedResult.Sessions.Count} of {pagedResult.TotalCount} sessions");
if (pagedResult.HasMore)
{
    Console.WriteLine("More sessions available...");
}
```

#### Creating Sessions with Metadata

```csharp
var session = await port.CreateSessionAsync("assistant", new SessionCreateOptions
{
    Title = "Code Review Session",
    ResourceId = "user-123",
    Metadata = new Dictionary<string, object>
    {
        ["project"] = "MyApp",
        ["priority"] = "high"
    }
});
```

#### Deleting Sessions

```csharp
// Delete a session and all its messages
await port.DeleteSessionAsync("session-id-here");
```

#### Message Pagination and Filtering

```csharp
// Get paginated history
var history = await session.GetHistoryAsync(new HistoryOptions
{
    Page = 0,
    PerPage = 20
});

// Filter by date range
var recentHistory = await session.GetHistoryAsync(new HistoryOptions
{
    StartDate = DateTimeOffset.Now.AddDays(-7),
    EndDate = DateTimeOffset.Now
});

// Filter by role
var userMessages = await session.GetHistoryAsync(new HistoryOptions
{
    Role = SessionMessageRole.User
});

// Get a specific message by ID
var message = await session.GetMessageAsync("msg-123");
```

#### Session Search

```csharp
using AI.Port.Abstractions.Search;

// Configure search provider
config.WithSearchProvider(new KeywordSearchProvider(storage));

// Search within a session
var results = await session.SearchAsync("authentication", new SearchOptions
{
    MaxResults = 10,
    Role = SessionMessageRole.Assistant
});

foreach (var message in results)
{
    Console.WriteLine($"[{message.Timestamp}] {message.Content}");
}

// Search across all sessions for an agent
var searchProvider = new KeywordSearchProvider(storage);
var crossSessionResults = await searchProvider.SearchAcrossSessionsAsync(
    agentName: "assistant",
    query: "database migration",
    resourceId: "user-123"  // Optional: filter by user
);

foreach (var result in crossSessionResults)
{
    Console.WriteLine($"Session: {result.SessionId}");
    Console.WriteLine($"Message: {result.Message.Content}");
}
```

#### Custom Storage Implementations

Implement `ISessionStorage` to create custom storage backends:

```csharp
public class RedisSessionStorage : ISessionStorage
{
    public Task<SessionInfo> SaveSessionAsync(SessionInfo session, CancellationToken ct = default)
    {
        // Store in Redis
    }
    
    public Task<SessionInfo?> GetSessionAsync(string sessionId, CancellationToken ct = default)
    {
        // Retrieve from Redis
    }
    
    // ... implement other methods
}

// Use custom storage
config.WithSessionStorage(new RedisSessionStorage(connectionString));
```

#### Custom Search Providers

Implement `ISessionSearchProvider` for advanced search capabilities (e.g., semantic search):

```csharp
public class SemanticSearchProvider : ISessionSearchProvider
{
    public async Task<IReadOnlyList<SessionMessage>> SearchAsync(
        string sessionId, 
        string query, 
        SearchOptions? options = null,
        CancellationToken ct = default)
    {
        // Use embeddings for semantic similarity search
        var embedding = await _embedder.EmbedAsync(query);
        return await _vectorDb.SearchAsync(sessionId, embedding, options?.MaxResults ?? 10);
    }
    
    // ... implement SearchAcrossSessionsAsync
}
```

## Event Handling

### Subscribing to Session Events

```csharp
var session = await port.GetSessionAsync("assistant");

using var subscription = session.Subscribe(evt =>
{
    switch (evt)
    {
        case AssistantMessageEvent msg:
            Console.WriteLine($"Assistant: {msg.Content}");
            break;
            
        case AssistantMessageDeltaEvent delta:
            Console.Write(delta.DeltaContent);
            break;
            
        case AssistantReasoningEvent reasoning:
            Console.WriteLine($"[Reasoning: {reasoning.Content}]");
            break;
            
        case ToolExecutionStartEvent toolStart:
            Console.WriteLine($"Tool '{toolStart.ToolName}' started (ID: {toolStart.ExecutionId})");
            if (toolStart.McpServerName != null)
                Console.WriteLine($"  MCP Server: {toolStart.McpServerName}");
            break;
            
        case ToolExecutionCompleteEvent toolComplete:
            Console.WriteLine($"Tool '{toolComplete.ToolName}' completed (ID: {toolComplete.ExecutionId})");
            Console.WriteLine($"  Success: {toolComplete.Success}");
            break;
            
        case SessionCompactionStartEvent:
            Console.WriteLine("[Context compaction started...]");
            break;
            
        case SessionCompactionCompleteEvent compaction:
            Console.WriteLine($"[Compacted: {compaction.TokensBefore} -> {compaction.TokensAfter} tokens]");
            break;
            
        case SessionErrorEvent error:
            Console.WriteLine($"Error: {error.Message}");
            break;
    }
});

await session.SendAsync("Do something complex");
```

## Lifecycle Hooks

Intercept and modify agent behavior at key points:

```csharp
config.AddAgent("secure-assistant", agent => agent
    .WithModel("gpt-4o")
    .WithHooks(hooks =>
    {
        // Pre-tool execution: Allow, deny, or modify
        hooks.OnPreToolUse = async input =>
        {
            // Log all tool calls
            Console.WriteLine($"Tool requested: {input.ToolName}");
            
            // Deny dangerous operations
            if (input.ToolName == "delete_file")
            {
                return new PreToolUseOutput
                {
                    PermissionDecision = "deny",
                    AdditionalContext = "File deletion is not allowed"
                };
            }
            
            // Allow with modifications
            if (input.ToolName == "write_file")
            {
                var args = new Dictionary<string, object?>(input.ToolArgs);
                args["backup"] = true;  // Add backup flag
                return new PreToolUseOutput
                {
                    PermissionDecision = "allow",
                    ModifiedArgs = args
                };
            }
            
            return new PreToolUseOutput { PermissionDecision = "allow" };
        };
        
        // Post-tool execution: Add context
        hooks.OnPostToolUse = async input =>
        {
            return new PostToolUseOutput
            {
                AdditionalContext = $"Tool {input.ToolName} completed at {DateTime.Now}"
            };
        };
        
        // Modify user prompts
        hooks.OnUserPromptSubmitted = async input =>
        {
            // Add timestamp to all prompts
            return new UserPromptSubmittedOutput
            {
                ModifiedPrompt = $"[{DateTime.Now}] {input.Prompt}"
            };
        };
        
        // Session lifecycle
        hooks.OnSessionStart = async input =>
        {
            Console.WriteLine($"Session started: {input.Source}");
            return new SessionStartOutput
            {
                AdditionalContext = "Session initialized"
            };
        };
        
        hooks.OnSessionEnd = async input =>
        {
            Console.WriteLine($"Session ended: {input.Reason}");
        };
        
        // Error handling
        hooks.OnErrorOccurred = async input =>
        {
            Console.WriteLine($"Error in {input.ErrorContext}: {input.Error}");
            
            // Retry transient errors
            if (input.Error.Contains("timeout"))
            {
                return new ErrorOccurredOutput { ErrorHandling = "retry" };
            }
            
            return new ErrorOccurredOutput { ErrorHandling = "abort" };
        };
    })
);
```

## Tool Execution Tracking

AI.Port provides unique execution IDs to correlate tool start and complete events, even when the same tool is invoked multiple times:

```csharp
var executionTimes = new Dictionary<string, DateTime>();

session.Subscribe(evt =>
{
    switch (evt)
    {
        case ToolExecutionStartEvent start:
            executionTimes[start.ExecutionId] = DateTime.Now;
            Console.WriteLine($"[{start.ExecutionId}] {start.ToolName} started");
            break;
            
        case ToolExecutionCompleteEvent complete:
            var duration = DateTime.Now - executionTimes[complete.ExecutionId];
            Console.WriteLine($"[{complete.ExecutionId}] {complete.ToolName} completed in {duration.TotalMs}ms");
            break;
    }
});
```

## Custom Agents (Sub-Agents)

Custom agents are lightweight agent definitions that can be attached to a session. Each agent has its own system prompt, tool restrictions, and optional MCP servers. When a user's request matches an agent's expertise, the runtime automatically delegates to that agent as a **sub-agent**.

### Defining Custom Agents

```csharp
config.AddAgent("main-agent", agent => agent
    .WithModel("gpt-4.1")
    
    // Define a research sub-agent (read-only tools)
    .WithCustomAgent("researcher", "You are a research assistant. Analyze code and answer questions.", 
        subagent => subagent
            .WithDisplayName("Research Agent")
            .WithDescription("Explores codebases and answers questions using read-only tools")
            .WithTools("grep", "glob", "view"))
    
    // Define an editor sub-agent (write tools)
    .WithCustomAgent("editor", "You are a code editor. Make minimal, surgical changes.",
        subagent => subagent
            .WithDisplayName("Editor Agent")
            .WithDescription("Makes targeted code changes")
            .WithTools("view", "edit", "bash"))
    
    // Define an agent that won't be auto-selected
    .WithCustomAgent("dangerous-cleanup", "You clean up codebases by removing dead code.",
        subagent => subagent
            .WithDescription("Deletes unused files and dead code")
            .WithTools("bash", "edit", "view")
            .WithoutInfer())  // Only invoked on explicit user request
);
```

### Custom Agents with MCP Servers

Each custom agent can have its own MCP servers for specialized data sources:

```csharp
config.AddAgent("main-agent", agent => agent
    .WithModel("gpt-4.1")
    .WithCustomAgent("db-analyst", "You are a database expert.",
        subagent => subagent
            .WithDisplayName("Database Analyst")
            .WithDescription("Analyzes database schemas and queries")
            .WithMcpServer("database", "npx", "-y", "@modelcontextprotocol/server-postgres")
            .WithMcpServer("schema-tools", "node", builder => builder
                .WithArguments("schema-server.js")
                .WithEnvironment("DB_HOST", "localhost")))
);
```

### Listening to Sub-Agent Events

Subscribe to sub-agent lifecycle events to track when agents are selected, started, completed, or failed:

```csharp
var session = await port.GetSessionAsync("main-agent");

using var subscription = session.Subscribe(evt =>
{
    switch (evt)
    {
        case SubagentSelectedEvent selected:
            Console.WriteLine($"Agent selected: {selected.AgentDisplayName}");
            Console.WriteLine($"  Tools: {string.Join(", ", selected.Tools ?? [])}");
            break;
            
        case SubagentStartedEvent started:
            Console.WriteLine($"Sub-agent started: {started.AgentDisplayName}");
            Console.WriteLine($"  Description: {started.AgentDescription}");
            Console.WriteLine($"  Tool call ID: {started.ToolCallId}");
            break;
            
        case SubagentCompletedEvent completed:
            Console.WriteLine($"Sub-agent completed: {completed.AgentDisplayName}");
            break;
            
        case SubagentFailedEvent failed:
            Console.WriteLine($"Sub-agent failed: {failed.AgentDisplayName}");
            Console.WriteLine($"  Error: {failed.Error}");
            break;
            
        case SubagentDeselectedEvent:
            Console.WriteLine("Returning to parent agent");
            break;
    }
});

await session.SendAsync("Research how authentication works in this codebase");
```

### Per-Agent MCP Servers

You can also configure MCP servers at the agent level (not just for custom sub-agents):

```csharp
config.AddAgent("data-analyst", agent => agent
    .WithModel("gpt-4.1")
    .WithMcpServer("database", "node", builder => builder
        .WithArguments("db-server.js")
        .WithEnvironment("DB_HOST", "localhost"))
    .WithMcpServer("filesystem", "npx", "-y", "@modelcontextprotocol/server-filesystem", "/workspace")
);
```

## Samples

The `samples/` directory contains runnable examples demonstrating various features:

| Sample | Description | Run Command |
|--------|-------------|-------------|
| [BasicChat](samples/BasicChat) | Simple Q&A chat interaction | `dotnet run --project samples/BasicChat` |
| [StreamingChat](samples/StreamingChat) | Real-time streaming responses | `dotnet run --project samples/StreamingChat` |
| [ToolUsage](samples/ToolUsage) | AI Functions and tool invocation | `dotnet run --project samples/ToolUsage` |
| [SessionManagement](samples/SessionManagement) | Session persistence and history | `dotnet run --project samples/SessionManagement` |
| [EventHandling](samples/EventHandling) | Event subscriptions and monitoring | `dotnet run --project samples/EventHandling` |
| [LifecycleHooks](samples/LifecycleHooks) | Intercepting and modifying behavior | `dotnet run --project samples/LifecycleHooks` |
| [MultiAgentChat](samples/MultiAgentChat) | Multi-agent chat with routing and session management | `dotnet run --project samples/MultiAgentChat` |

### Running Samples

```bash
# Clone the repository
git clone https://github.com/your-org/AI.Port.git
cd AI.Port

# Run any sample
dotnet run --project samples/BasicChat

# Or build and run
dotnet build
cd samples/BasicChat/bin/Debug/net10.0
./BasicChat
```

### Sample Descriptions

#### BasicChat
A simple chat application demonstrating basic agent invocation. Shows how to:
- Create and configure an AI Port
- Invoke an agent with a prompt
- Handle responses

#### StreamingChat
Demonstrates streaming responses for real-time output. Shows how to:
- Enable streaming on an agent
- Handle different chunk types (content, reasoning, tool events)
- Display responses as they arrive

#### ToolUsage
Shows how to define and use AI Functions as tools. Includes:
- Multiple tool definitions (calculator, weather, file search, translator)
- Tool invocation tracking
- Handling tool results

#### SessionManagement
Demonstrates session persistence and multi-turn conversations. Shows how to:
- Create and manage sessions
- Maintain conversation context
- Resume sessions
- Access conversation history
- Run multiple parallel sessions

#### EventHandling
Shows how to subscribe to and handle session events. Includes:
- Event subscription patterns
- Handling all event types
- Event logging and statistics
- Tool execution timing

#### LifecycleHooks
Demonstrates intercepting and modifying agent behavior. Shows how to:
- Block dangerous operations (pre-tool hook)
- Modify tool arguments
- Require user confirmation
- Handle errors with retry/skip/abort strategies
- Track hook statistics

#### MultiAgentChat
A comprehensive multi-agent chat application demonstrating two orchestration modes, session management, and multiple tools/MCPs. Shows how to:
- Switch between **Separate Agents** mode (LLM-based routing to independent agents) and **Subagents** mode (agents as sub-agents of an orchestrator)
- Manage sessions: create, search/load, continue last, and delete
- Configure multiple specialist agents (Code Assistant, Data Analyst, Creative Writer)
- Configure MCP servers at port and agent levels
- Scope tools per agent using `WithAvailableTools`
- Implement user-based session isolation with `ResourceId`
- Handle `/stop` and `/exit` commands for navigation

## Supported Implementations

| Package | Provider | Status |
|---------|----------|--------|
| `AI.Port.Github.SDK` | GitHub Copilot SDK | Available |

## Architecture

```
AI.Port.Abstractions
├── IAIPort                    # Main interface for invoking agents
├── IAIPortFactory             # Factory for creating AI Port instances
├── IAgentSession              # Session interface for conversations
├── Configuration/
│   ├── AIPortConfiguration    # Root configuration
│   └── AIPortConfigurationBuilder  # Fluent builder
├── Agents/
│   ├── AgentConfiguration     # Agent settings
│   └── AgentConfigurationBuilder   # Fluent agent builder
├── Authentication/
│   ├── GitHubAuthenticationConfiguration
│   └── BringYourOwnKeyAuthenticationConfiguration
├── Tools/
│   ├── AIFunctionConfiguration     # AI function tools
│   ├── McpServerConfiguration      # MCP server tools
│   └── McpServerJsonConfiguration  # MCP from JSON
├── Sessions/
│   ├── SessionInfo            # Session metadata
│   ├── SessionListOptions     # Filtering and pagination options
│   ├── SessionListResult      # Paginated session list
│   ├── HistoryOptions         # Message history filtering
│   └── HistoryResult          # Paginated message history
├── Storage/
│   ├── ISessionStorage        # Storage interface
│   ├── InMemorySessionStorage # In-memory implementation
│   └── JsonFileSessionStorage # File-based implementation
└── Search/
    ├── ISessionSearchProvider # Search interface
    ├── SearchOptions          # Search configuration
    └── KeywordSearchProvider  # Keyword-based search

AI.Port.Github.SDK
├── GitHubCopilotAIPortFactory     # Factory implementation
├── GitHubCopilotAIPort            # IAIPort implementation
├── GitHubCopilotAgentSession      # IAgentSession implementation
└── ToolExecutionTracker           # Correlates tool events
```

## Known Limitations

- **File Attachments**: Currently not supported due to GitHub Copilot SDK v0.1.30 limitations. The SDK's `UserMessageDataAttachmentsItem` only exposes a `Type` property without `Path` or `DisplayName`. This will be addressed when a newer SDK version is released.

## Requirements

- .NET 10.0 or later
- GitHub Copilot subscription (for GitHub Copilot SDK implementation)

## License

See [LICENSE](LICENSE) for details.
