using System.Runtime.CompilerServices;
using System.Threading.Channels;
using AI.Port.Abstractions;
using AI.Port.Abstractions.Search;
using AI.Port.Abstractions.Sessions;
using AI.Port.Abstractions.Storage;
using GitHub.Copilot.SDK;
using SdkSessionEvent = GitHub.Copilot.SDK.SessionEvent;
using SdkAssistantMessageEvent = GitHub.Copilot.SDK.AssistantMessageEvent;
using SdkAssistantMessageDeltaEvent = GitHub.Copilot.SDK.AssistantMessageDeltaEvent;
using SdkAssistantReasoningEvent = GitHub.Copilot.SDK.AssistantReasoningEvent;
using SdkAssistantReasoningDeltaEvent = GitHub.Copilot.SDK.AssistantReasoningDeltaEvent;
using SdkToolExecutionStartEvent = GitHub.Copilot.SDK.ToolExecutionStartEvent;
using SdkToolExecutionCompleteEvent = GitHub.Copilot.SDK.ToolExecutionCompleteEvent;
using SdkSessionIdleEvent = GitHub.Copilot.SDK.SessionIdleEvent;
using SdkSessionErrorEvent = GitHub.Copilot.SDK.SessionErrorEvent;
using SdkSessionStartEvent = GitHub.Copilot.SDK.SessionStartEvent;
using SdkSessionCompactionStartEvent = GitHub.Copilot.SDK.SessionCompactionStartEvent;
using SdkSessionCompactionCompleteEvent = GitHub.Copilot.SDK.SessionCompactionCompleteEvent;
using SdkUserMessageEvent = GitHub.Copilot.SDK.UserMessageEvent;
using SdkSubagentSelectedEvent = GitHub.Copilot.SDK.SubagentSelectedEvent;
using SdkSubagentStartedEvent = GitHub.Copilot.SDK.SubagentStartedEvent;
using SdkSubagentCompletedEvent = GitHub.Copilot.SDK.SubagentCompletedEvent;
using SdkSubagentFailedEvent = GitHub.Copilot.SDK.SubagentFailedEvent;
using SdkSubagentDeselectedEvent = GitHub.Copilot.SDK.SubagentDeselectedEvent;

namespace AI.Port.Github.SDK;

/// <summary>
/// Agent session implementation using the GitHub Copilot SDK.
/// </summary>
internal sealed class GitHubCopilotAgentSession : IAgentSession
{
    private readonly CopilotSession _copilotSession;
    private readonly ISessionStorage _storage;
    private readonly ISessionSearchProvider _searchProvider;
    private readonly ToolExecutionTracker _toolTracker = new();
    private readonly List<Action<Abstractions.SessionEvent>> _subscribers = [];
    private SessionInfo _sessionInfo;
    private IDisposable? _eventSubscription;
    private bool _disposed;

    public GitHubCopilotAgentSession(
        string agentName,
        CopilotSession copilotSession,
        ISessionStorage storage,
        ISessionSearchProvider searchProvider,
        SessionInfo sessionInfo)
    {
        AgentName = agentName;
        _copilotSession = copilotSession;
        _storage = storage;
        _searchProvider = searchProvider;
        _sessionInfo = sessionInfo;
        SessionId = copilotSession.SessionId;
        WorkspacePath = copilotSession.WorkspacePath;

        // Subscribe to SDK session events and forward them to our subscribers
        _eventSubscription = _copilotSession.On(OnSdkEvent);
    }

    /// <inheritdoc />
    public string SessionId { get; }

    /// <inheritdoc />
    public string AgentName { get; }

    /// <inheritdoc />
    public string? WorkspacePath { get; }

    /// <inheritdoc />
    public string? ResourceId => _sessionInfo.ResourceId;

    /// <inheritdoc />
    public string? Title => _sessionInfo.Title;

    /// <inheritdoc />
    public IReadOnlyDictionary<string, object>? Metadata => _sessionInfo.Metadata;

    /// <inheritdoc />
    public DateTimeOffset CreatedAt => _sessionInfo.CreatedAt;

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt => _sessionInfo.UpdatedAt;

    /// <inheritdoc />
    public async Task SetTitleAsync(string title, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _sessionInfo = _sessionInfo with
        {
            Title = title,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        await _storage.SaveSessionAsync(_sessionInfo, cancellationToken);
    }

    /// <inheritdoc />
    public async Task UpdateMetadataAsync(string key, object value, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var metadata = _sessionInfo.Metadata is not null
            ? new Dictionary<string, object>(_sessionInfo.Metadata)
            : new Dictionary<string, object>();

        metadata[key] = value;

        _sessionInfo = _sessionInfo with
        {
            Metadata = metadata,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        await _storage.SaveSessionAsync(_sessionInfo, cancellationToken);
    }

    /// <inheritdoc />
    public Task<AgentResponse> SendAsync(string prompt, CancellationToken cancellationToken = default)
    {
        return SendAsync(new AgentInvocationOptions { Prompt = prompt }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AgentResponse> SendAsync(AgentInvocationOptions options, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var messageOptions = BuildMessageOptions(options);
        var tcs = new TaskCompletionSource<AgentResponse>();
        string? content = null;
        string? reasoning = null;

        void handler(SdkSessionEvent evt)
        {
            switch (evt)
            {
                case SdkAssistantMessageEvent msg:
                    content = msg.Data.Content;
                    break;
                case SdkAssistantReasoningEvent reasoningEvt:
                    reasoning = reasoningEvt.Data.Content;
                    break;
                case SdkSessionIdleEvent:
                    tcs.TrySetResult(new AgentResponse
                    {
                        Content = content ?? string.Empty,
                        Reasoning = reasoning,
                        SessionId = SessionId
                    });
                    break;
                case SdkSessionErrorEvent errorEvt:
                    tcs.TrySetException(new InvalidOperationException(errorEvt.Data.Message));
                    break;
            }
        }

        using var subscription = _copilotSession.On(handler);

        // Handle cancellation
        using var registration = cancellationToken.Register(() =>
        {
            tcs.TrySetCanceled(cancellationToken);
        });

        // Send the message
        await _copilotSession.SendAsync(messageOptions);

        return await tcs.Task;
    }

    /// <inheritdoc />
    public IAsyncEnumerable<AgentResponseChunk> SendStreamingAsync(string prompt, CancellationToken cancellationToken = default)
    {
        return SendStreamingAsync(new AgentInvocationOptions { Prompt = prompt }, cancellationToken);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<AgentResponseChunk> SendStreamingAsync(
        AgentInvocationOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var messageOptions = BuildMessageOptions(options);

        // Use a channel to stream events
        var channel = Channel.CreateUnbounded<AgentResponseChunk>();
        var writer = channel.Writer;
        var completed = false;
        var localTracker = new ToolExecutionTracker();

        void handler(SdkSessionEvent evt)
        {
            if (completed) return;

            switch (evt)
            {
                case SdkAssistantMessageDeltaEvent delta:
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.Content,
                        Content = delta.Data.DeltaContent,
                        SessionId = SessionId
                    });
                    break;
                case SdkAssistantReasoningDeltaEvent reasoningDelta:
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.Reasoning,
                        Content = reasoningDelta.Data.DeltaContent,
                        SessionId = SessionId
                    });
                    break;
                case SdkToolExecutionStartEvent toolStart:
                    localTracker.RecordStart(
                        toolStart.Data.ToolCallId,
                        toolStart.Data.ToolName,
                        toolStart.Data.Arguments,
                        toolStart.Data.McpServerName,
                        toolStart.Data.McpToolName,
                        toolStart.Data.ParentToolCallId);
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.ToolStart,
                        Content = toolStart.Data.ToolName,
                        ExecutionId = toolStart.Data.ToolCallId,
                        SessionId = SessionId
                    });
                    break;
                case SdkToolExecutionCompleteEvent toolComplete:
                    var info = localTracker.RecordComplete(
                        toolComplete.Data.ToolCallId,
                        toolComplete.Data.Success);
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.ToolComplete,
                        Content = info?.ToolName ?? "unknown",
                        ExecutionId = toolComplete.Data.ToolCallId,
                        SessionId = SessionId
                    });
                    break;
                case SdkSubagentSelectedEvent selected:
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.SubagentSelected,
                        Content = selected.Data.AgentName,
                        AgentName = selected.Data.AgentName,
                        AgentDisplayName = selected.Data.AgentDisplayName,
                        Tools = selected.Data.Tools?.ToList(),
                        SessionId = SessionId
                    });
                    break;
                case SdkSubagentStartedEvent started:
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.SubagentStarted,
                        Content = started.Data.AgentName,
                        AgentName = started.Data.AgentName,
                        AgentDisplayName = started.Data.AgentDisplayName,
                        AgentDescription = started.Data.AgentDescription,
                        ToolCallId = started.Data.ToolCallId,
                        SessionId = SessionId
                    });
                    break;
                case SdkSubagentCompletedEvent completedEvt:
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.SubagentCompleted,
                        Content = completedEvt.Data.AgentName,
                        AgentName = completedEvt.Data.AgentName,
                        AgentDisplayName = completedEvt.Data.AgentDisplayName,
                        ToolCallId = completedEvt.Data.ToolCallId,
                        SessionId = SessionId
                    });
                    break;
                case SdkSubagentFailedEvent failed:
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.SubagentFailed,
                        Content = failed.Data.AgentName,
                        AgentName = failed.Data.AgentName,
                        AgentDisplayName = failed.Data.AgentDisplayName,
                        ToolCallId = failed.Data.ToolCallId,
                        Error = failed.Data.Error,
                        SessionId = SessionId
                    });
                    break;
                case SdkSubagentDeselectedEvent:
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.SubagentDeselected,
                        Content = string.Empty,
                        SessionId = SessionId
                    });
                    break;
                case SdkSessionIdleEvent:
                    completed = true;
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.Idle,
                        Content = string.Empty,
                        SessionId = SessionId
                    });
                    writer.TryComplete();
                    break;
                case SdkSessionErrorEvent errorEvt:
                    completed = true;
                    writer.TryWrite(new AgentResponseChunk
                    {
                        Type = AgentResponseChunkType.Error,
                        Content = errorEvt.Data.Message,
                        Error = errorEvt.Data.Message,
                        SessionId = SessionId
                    });
                    writer.TryComplete();
                    break;
            }
        }

        using var subscription = _copilotSession.On(handler);

        // Send the message
        await _copilotSession.SendAsync(messageOptions);

        // Yield chunks as they arrive
        await foreach (var chunk in channel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return chunk;
        }
    }

    /// <inheritdoc />
    public async Task AbortAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _copilotSession.AbortAsync();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SessionMessage>> GetHistoryAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var events = await _copilotSession.GetMessagesAsync();
        var messages = new List<SessionMessage>();
        var messageIndex = 0;

        foreach (var evt in events)
        {
            switch (evt)
            {
                case SdkUserMessageEvent userMsg:
                    messages.Add(new SessionMessage
                    {
                        MessageId = $"{SessionId}-msg-{messageIndex++}",
                        Role = SessionMessageRole.User,
                        Content = userMsg.Data.Content,
                        Timestamp = DateTimeOffset.UtcNow
                    });
                    break;
                case SdkAssistantMessageEvent assistantMsg:
                    messages.Add(new SessionMessage
                    {
                        MessageId = $"{SessionId}-msg-{messageIndex++}",
                        Role = SessionMessageRole.Assistant,
                        Content = assistantMsg.Data.Content,
                        Timestamp = DateTimeOffset.UtcNow
                    });
                    break;
            }
        }

        return messages;
    }

    /// <inheritdoc />
    public async Task<HistoryResult> GetHistoryAsync(HistoryOptions options, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        // Get all messages first
        var allMessages = await GetHistoryAsync(cancellationToken);

        // Apply filters
        IEnumerable<SessionMessage> filtered = allMessages;

        if (options.Role.HasValue)
        {
            filtered = filtered.Where(m => m.Role == options.Role.Value);
        }

        if (options.StartDate.HasValue)
        {
            filtered = filtered.Where(m => m.Timestamp >= options.StartDate.Value);
        }

        if (options.EndDate.HasValue)
        {
            filtered = filtered.Where(m => m.Timestamp <= options.EndDate.Value);
        }

        var filteredList = filtered.ToList();
        var totalCount = filteredList.Count;

        // Apply pagination
        var page = options.Page ?? 0;
        var perPage = options.PerPage ?? 50;

        var pagedMessages = filteredList
            .Skip(page * perPage)
            .Take(perPage)
            .ToList();

        var hasMore = (page + 1) * perPage < totalCount;

        return new HistoryResult
        {
            Messages = pagedMessages,
            HasMore = hasMore,
            TotalCount = totalCount
        };
    }

    /// <inheritdoc />
    public async Task<SessionMessage?> GetMessageAsync(string messageId, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var messages = await GetHistoryAsync(cancellationToken);
        return messages.FirstOrDefault(m => m.MessageId == messageId);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SessionMessage>> SearchAsync(
        string query,
        SearchOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        return await _searchProvider.SearchAsync(SessionId, query, options, cancellationToken);
    }

    /// <inheritdoc />
    public IDisposable Subscribe(Action<Abstractions.SessionEvent> handler)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _subscribers.Add(handler);
        return new Subscription(() => _subscribers.Remove(handler));
    }

    private void OnSdkEvent(SdkSessionEvent evt)
    {
        Abstractions.SessionEvent? abstractEvent = evt switch
        {
            SdkUserMessageEvent userMsg => new Abstractions.UserMessageEvent { Content = userMsg.Data.Content },
            SdkAssistantMessageEvent assistantMsg => new Abstractions.AssistantMessageEvent { Content = assistantMsg.Data.Content },
            SdkAssistantMessageDeltaEvent delta => new Abstractions.AssistantMessageDeltaEvent { DeltaContent = delta.Data.DeltaContent },
            SdkAssistantReasoningEvent reasoning => new Abstractions.AssistantReasoningEvent { Content = reasoning.Data.Content },
            SdkAssistantReasoningDeltaEvent reasoningDelta => new Abstractions.AssistantReasoningDeltaEvent { DeltaContent = reasoningDelta.Data.DeltaContent },
            SdkToolExecutionStartEvent toolStart => MapToolStart(toolStart),
            SdkToolExecutionCompleteEvent toolComplete => MapToolComplete(toolComplete),
            SdkSessionStartEvent => new Abstractions.SessionStartEvent(),
            SdkSessionIdleEvent => new Abstractions.SessionIdleEvent(),
            SdkSessionErrorEvent errorEvt => new Abstractions.SessionErrorEvent { Message = errorEvt.Data.Message },
            SdkSessionCompactionStartEvent => new Abstractions.SessionCompactionStartEvent(),
            SdkSessionCompactionCompleteEvent => new Abstractions.SessionCompactionCompleteEvent(),
            SdkSubagentSelectedEvent selected => new Abstractions.SubagentSelectedEvent
            {
                AgentName = selected.Data.AgentName,
                AgentDisplayName = selected.Data.AgentDisplayName,
                Tools = selected.Data.Tools?.ToList()
            },
            SdkSubagentStartedEvent started => new Abstractions.SubagentStartedEvent
            {
                ToolCallId = started.Data.ToolCallId,
                AgentName = started.Data.AgentName,
                AgentDisplayName = started.Data.AgentDisplayName,
                AgentDescription = started.Data.AgentDescription
            },
            SdkSubagentCompletedEvent completed => new Abstractions.SubagentCompletedEvent
            {
                ToolCallId = completed.Data.ToolCallId,
                AgentName = completed.Data.AgentName,
                AgentDisplayName = completed.Data.AgentDisplayName
            },
            SdkSubagentFailedEvent failed => new Abstractions.SubagentFailedEvent
            {
                ToolCallId = failed.Data.ToolCallId,
                AgentName = failed.Data.AgentName,
                AgentDisplayName = failed.Data.AgentDisplayName,
                Error = failed.Data.Error
            },
            SdkSubagentDeselectedEvent => new Abstractions.SubagentDeselectedEvent(),
            _ => null
        };

        if (abstractEvent is not null)
        {
            NotifySubscribers(abstractEvent);
        }
    }

    private Abstractions.ToolExecutionStartEvent MapToolStart(SdkToolExecutionStartEvent toolStart)
    {
        var data = toolStart.Data;

        // Track the execution for correlation with complete event
        _toolTracker.RecordStart(
            data.ToolCallId,
            data.ToolName,
            data.Arguments,
            data.McpServerName,
            data.McpToolName,
            data.ParentToolCallId);

        return new Abstractions.ToolExecutionStartEvent
        {
            ExecutionId = data.ToolCallId,
            ToolName = data.ToolName,
            Arguments = data.Arguments,
            McpServerName = data.McpServerName,
            McpToolName = data.McpToolName,
            ParentExecutionId = data.ParentToolCallId
        };
    }

    private Abstractions.ToolExecutionCompleteEvent MapToolComplete(SdkToolExecutionCompleteEvent toolComplete)
    {
        var data = toolComplete.Data;

        // Get the tracked execution info to retrieve the tool name
        var info = _toolTracker.RecordComplete(data.ToolCallId, data.Success);

        return new Abstractions.ToolExecutionCompleteEvent
        {
            ExecutionId = data.ToolCallId,
            ToolName = info?.ToolName ?? "unknown",
            Success = data.Success,
            Result = data.Result,
            Error = data.Error,
            ParentExecutionId = info?.ParentToolCallId
        };
    }

    private void NotifySubscribers(Abstractions.SessionEvent @event)
    {
        foreach (var subscriber in _subscribers)
        {
            subscriber(@event);
        }
    }

    private static MessageOptions BuildMessageOptions(AgentInvocationOptions options)
    {
        var messageOptions = new MessageOptions
        {
            Prompt = options.Prompt
        };

        // Note: The SDK's UserMessageDataAttachmentsItem only has a 'Type' property
        // in version 0.1.30. Path and DisplayName are not available.
        // Attachments cannot be supported until a newer SDK version exposes these properties.

        return messageOptions;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;
        _subscribers.Clear();
        _toolTracker.Clear();
        _eventSubscription?.Dispose();

        await _copilotSession.DisposeAsync();
    }

    private sealed class Subscription : IDisposable
    {
        private readonly Action _unsubscribe;

        public Subscription(Action unsubscribe) => _unsubscribe = unsubscribe;

        public void Dispose() => _unsubscribe();
    }
}
