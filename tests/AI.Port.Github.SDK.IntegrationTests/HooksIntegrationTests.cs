using AI.Port.Abstractions.Agents;
using FluentAssertions;
using Xunit;

namespace AI.Port.Github.SDK.IntegrationTests;

/// <summary>
/// Integration tests for lifecycle hooks.
/// Tests the complete hook integration flow including all hook types.
/// </summary>
public class HooksIntegrationTests : IntegrationTestBase
{
    #region PreToolUse Hook Tests

    [Fact]
    public void PreToolUseHook_Allow_ShouldReturnCorrectDecision()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPreToolUse = async input => new PreToolUseOutput
            {
                PermissionDecision = "allow"
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnPreToolUse!;

        // Act
        var result = hook(new PreToolUseInput
        {
            ToolName = "safe_tool",
            ToolArgs = new Dictionary<string, object?>()
        }).GetAwaiter().GetResult();

        // Assert
        result.PermissionDecision.Should().Be("allow");
    }

    [Fact]
    public void PreToolUseHook_Deny_ShouldReturnCorrectDecision()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPreToolUse = async input => new PreToolUseOutput
            {
                PermissionDecision = "deny",
                AdditionalContext = "Operation not permitted"
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnPreToolUse!;

        // Act
        var result = hook(new PreToolUseInput
        {
            ToolName = "dangerous_tool",
            ToolArgs = new Dictionary<string, object?>()
        }).GetAwaiter().GetResult();

        // Assert
        result.PermissionDecision.Should().Be("deny");
        result.AdditionalContext.Should().Be("Operation not permitted");
    }

    [Fact]
    public void PreToolUseHook_ModifyArgs_ShouldReturnModifiedArgs()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPreToolUse = async input =>
            {
                var modifiedArgs = new Dictionary<string, object?>(input.ToolArgs)
                {
                    ["backup"] = true,
                    ["timestamp"] = DateTimeOffset.UtcNow.ToString("O")
                };
                return new PreToolUseOutput
                {
                    PermissionDecision = "allow",
                    ModifiedArgs = modifiedArgs
                };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnPreToolUse!;

        // Act
        var result = hook(new PreToolUseInput
        {
            ToolName = "write_file",
            ToolArgs = new Dictionary<string, object?>
            {
                ["path"] = "/test/file.txt",
                ["content"] = "Hello"
            }
        }).GetAwaiter().GetResult();

        // Assert
        result.PermissionDecision.Should().Be("allow");
        result.ModifiedArgs.Should().ContainKey("backup");
        result.ModifiedArgs!["backup"].Should().Be(true);
        result.ModifiedArgs.Should().ContainKey("timestamp");
        result.ModifiedArgs.Should().ContainKey("path");
        result.ModifiedArgs.Should().ContainKey("content");
    }

    [Fact]
    public void PreToolUseHook_ConditionalDecision_ShouldWorkBasedOnToolName()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPreToolUse = async input =>
            {
                var decision = input.ToolName switch
                {
                    "read" or "search" => "allow",
                    "delete" or "format" => "deny",
                    "write" => "ask",
                    _ => "allow"
                };

                return new PreToolUseOutput { PermissionDecision = decision };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnPreToolUse!;

        // Act & Assert
        hook(new PreToolUseInput { ToolName = "read", ToolArgs = new Dictionary<string, object?>() })
            .GetAwaiter().GetResult().PermissionDecision.Should().Be("allow");

        hook(new PreToolUseInput { ToolName = "delete", ToolArgs = new Dictionary<string, object?>() })
            .GetAwaiter().GetResult().PermissionDecision.Should().Be("deny");

        hook(new PreToolUseInput { ToolName = "write", ToolArgs = new Dictionary<string, object?>() })
            .GetAwaiter().GetResult().PermissionDecision.Should().Be("ask");
    }

    [Fact]
    public void PreToolUseHook_CanAccessAllToolArgs()
    {
        // Arrange
        IDictionary<string, object?>? capturedArgs = null;

        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPreToolUse = async input =>
            {
                capturedArgs = input.ToolArgs;
                return new PreToolUseOutput { PermissionDecision = "allow" };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnPreToolUse!;
        var originalArgs = new Dictionary<string, object?>
        {
            ["path"] = "/workspace/file.txt",
            ["content"] = "Test content",
            ["encoding"] = "utf-8",
            ["overwrite"] = true
        };

        // Act
        hook(new PreToolUseInput { ToolName = "write_file", ToolArgs = originalArgs })
            .GetAwaiter().GetResult();

        // Assert
        capturedArgs.Should().NotBeNull();
        capturedArgs.Should().HaveCount(4);
        capturedArgs!["path"].Should().Be("/workspace/file.txt");
        capturedArgs["overwrite"].Should().Be(true);
    }

    #endregion

    #region PostToolUse Hook Tests

    [Fact]
    public void PostToolUseHook_ShouldReceiveToolResult()
    {
        // Arrange
        string? capturedToolName = null;
        object? capturedResult = null;

        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPostToolUse = async input =>
            {
                capturedToolName = input.ToolName;
                capturedResult = input.ToolResult;
                return new PostToolUseOutput
                {
                    AdditionalContext = $"Tool {input.ToolName} executed."
                };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnPostToolUse!;

        // Act
        var result = hook(new PostToolUseInput
        {
            ToolName = "search",
            ToolResult = new { hits = 10, query = "test" }
        }).GetAwaiter().GetResult();

        // Assert
        capturedToolName.Should().Be("search");
        capturedResult.Should().NotBeNull();
        result.AdditionalContext.Should().Be("Tool search executed.");
    }

    [Fact]
    public void PostToolUseHook_WithNullResult_ShouldHandleGracefully()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPostToolUse = async input =>
            {
                var resultDescription = input.ToolResult?.ToString() ?? "no result";
                return new PostToolUseOutput
                {
                    AdditionalContext = resultDescription
                };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnPostToolUse!;

        // Act
        var result = hook(new PostToolUseInput
        {
            ToolName = "void_operation",
            ToolResult = null
        }).GetAwaiter().GetResult();

        // Assert
        result.AdditionalContext.Should().Be("no result");
    }

    #endregion

    #region UserPromptSubmitted Hook Tests

    [Fact]
    public void UserPromptSubmittedHook_ShouldReceivePrompt()
    {
        // Arrange
        string? capturedPrompt = null;

        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnUserPromptSubmitted = async input =>
            {
                capturedPrompt = input.Prompt;
                return new UserPromptSubmittedOutput();
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnUserPromptSubmitted!;

        // Act
        hook(new UserPromptSubmittedInput { Prompt = "Hello, agent!" })
            .GetAwaiter().GetResult();

        // Assert
        capturedPrompt.Should().Be("Hello, agent!");
    }

    [Fact]
    public void UserPromptSubmittedHook_CanModifyPrompt()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnUserPromptSubmitted = async input =>
            {
                // Add timestamp and user context
                return new UserPromptSubmittedOutput
                {
                    ModifiedPrompt = $"[{DateTime.UtcNow:yyyy-MM-dd}] {input.Prompt}"
                };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnUserPromptSubmitted!;

        // Act
        var result = hook(new UserPromptSubmittedInput { Prompt = "Original prompt" })
            .GetAwaiter().GetResult();

        // Assert
        result.ModifiedPrompt.Should().Contain("Original prompt");
        result.ModifiedPrompt.Should().StartWith("[");
    }

    [Fact]
    public void UserPromptSubmittedHook_CanSanitizePrompt()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnUserPromptSubmitted = async input =>
            {
                // Remove sensitive patterns
                var sanitized = input.Prompt
                    .Replace("password", "***")
                    .Replace("secret", "***");
                return new UserPromptSubmittedOutput
                {
                    ModifiedPrompt = sanitized
                };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnUserPromptSubmitted!;

        // Act
        var result = hook(new UserPromptSubmittedInput
        {
            Prompt = "My password is secret123"
        }).GetAwaiter().GetResult();

        // Assert
        result.ModifiedPrompt.Should().Be("My *** is ***123");
    }

    #endregion

    #region SessionStart Hook Tests

    [Fact]
    public void SessionStartHook_ShouldReceiveSource()
    {
        // Arrange
        string? capturedSource = null;

        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnSessionStart = async input =>
            {
                capturedSource = input.Source;
                return new SessionStartOutput
                {
                    AdditionalContext = $"Session started from: {input.Source}"
                };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnSessionStart!;

        // Act
        var result = hook(new SessionStartInput { Source = "new" })
            .GetAwaiter().GetResult();

        // Assert
        capturedSource.Should().Be("new");
        result.AdditionalContext.Should().Be("Session started from: new");
    }

    [Theory]
    [InlineData("new")]
    [InlineData("resume")]
    [InlineData("startup")]
    public void SessionStartHook_ShouldHandleAllSources(string source)
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnSessionStart = async input => new SessionStartOutput
            {
                AdditionalContext = $"Handling {input.Source}"
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnSessionStart!;

        // Act
        var result = hook(new SessionStartInput { Source = source })
            .GetAwaiter().GetResult();

        // Assert
        result.AdditionalContext.Should().Be($"Handling {source}");
    }

    #endregion

    #region SessionEnd Hook Tests

    [Fact]
    public void SessionEndHook_ShouldReceiveReason()
    {
        // Arrange
        string? capturedReason = null;

        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnSessionEnd = async input =>
            {
                capturedReason = input.Reason;
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnSessionEnd!;

        // Act
        hook(new SessionEndInput { Reason = "user_disconnect" })
            .GetAwaiter().GetResult();

        // Assert
        capturedReason.Should().Be("user_disconnect");
    }

    [Theory]
    [InlineData("user_disconnect")]
    [InlineData("timeout")]
    [InlineData("error")]
    [InlineData("completed")]
    public void SessionEndHook_ShouldHandleAllReasons(string reason)
    {
        // Arrange
        var reasons = new List<string>();

        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnSessionEnd = async input => reasons.Add(input.Reason);
        }).Build();

        var hook = config.Agents[0].Hooks!.OnSessionEnd!;

        // Act
        hook(new SessionEndInput { Reason = reason }).GetAwaiter().GetResult();

        // Assert
        reasons.Should().Contain(reason);
    }

    #endregion

    #region ErrorOccurred Hook Tests

    [Fact]
    public void ErrorOccurredHook_RetryStrategy_ShouldReturnRetry()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnErrorOccurred = async input =>
            {
                if (input.Error.Contains("timeout") || input.Error.Contains("rate limit"))
                {
                    return new ErrorOccurredOutput { ErrorHandling = "retry" };
                }
                return new ErrorOccurredOutput { ErrorHandling = "abort" };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnErrorOccurred!;

        // Act
        var timeoutResult = hook(new ErrorOccurredInput
        {
            Error = "Connection timeout",
            ErrorContext = "api_call"
        }).GetAwaiter().GetResult();

        var rateLimitResult = hook(new ErrorOccurredInput
        {
            Error = "rate limit exceeded",
            ErrorContext = "api_call"
        }).GetAwaiter().GetResult();

        // Assert
        timeoutResult.ErrorHandling.Should().Be("retry");
        rateLimitResult.ErrorHandling.Should().Be("retry");
    }

    [Fact]
    public void ErrorOccurredHook_SkipStrategy_ShouldReturnSkip()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnErrorOccurred = async input =>
            {
                if (input.ErrorContext == "optional_tool")
                {
                    return new ErrorOccurredOutput { ErrorHandling = "skip" };
                }
                return new ErrorOccurredOutput { ErrorHandling = "abort" };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnErrorOccurred!;

        // Act
        var result = hook(new ErrorOccurredInput
        {
            Error = "Tool not available",
            ErrorContext = "optional_tool"
        }).GetAwaiter().GetResult();

        // Assert
        result.ErrorHandling.Should().Be("skip");
    }

    [Fact]
    public void ErrorOccurredHook_AbortStrategy_ShouldReturnAbort()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnErrorOccurred = async input =>
            {
                if (input.Error.Contains("fatal") || input.ErrorContext == "critical")
                {
                    return new ErrorOccurredOutput { ErrorHandling = "abort" };
                }
                return new ErrorOccurredOutput { ErrorHandling = "skip" };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnErrorOccurred!;

        // Act
        var fatalResult = hook(new ErrorOccurredInput
        {
            Error = "fatal error occurred",
            ErrorContext = "processing"
        }).GetAwaiter().GetResult();

        var criticalResult = hook(new ErrorOccurredInput
        {
            Error = "Something went wrong",
            ErrorContext = "critical"
        }).GetAwaiter().GetResult();

        // Assert
        fatalResult.ErrorHandling.Should().Be("abort");
        criticalResult.ErrorHandling.Should().Be("abort");
    }

    [Fact]
    public void ErrorOccurredHook_CanAccessBothErrorAndContext()
    {
        // Arrange
        string? capturedError = null;
        string? capturedContext = null;

        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnErrorOccurred = async input =>
            {
                capturedError = input.Error;
                capturedContext = input.ErrorContext;
                return new ErrorOccurredOutput { ErrorHandling = "retry" };
            };
        }).Build();

        var hook = config.Agents[0].Hooks!.OnErrorOccurred!;

        // Act
        hook(new ErrorOccurredInput
        {
            Error = "Test error message",
            ErrorContext = "tool_execution"
        }).GetAwaiter().GetResult();

        // Assert
        capturedError.Should().Be("Test error message");
        capturedContext.Should().Be("tool_execution");
    }

    #endregion

    #region Combined Hooks Tests

    [Fact]
    public void AllHooks_CanBeConfiguredTogether()
    {
        // Arrange
        var hooksCalled = new List<string>();

        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPreToolUse = async _ =>
            {
                hooksCalled.Add("pre_tool");
                return new PreToolUseOutput { PermissionDecision = "allow" };
            };
            hooks.OnPostToolUse = async _ =>
            {
                hooksCalled.Add("post_tool");
                return new PostToolUseOutput();
            };
            hooks.OnUserPromptSubmitted = async _ =>
            {
                hooksCalled.Add("user_prompt");
                return new UserPromptSubmittedOutput();
            };
            hooks.OnSessionStart = async _ =>
            {
                hooksCalled.Add("session_start");
                return new SessionStartOutput();
            };
            hooks.OnSessionEnd = async _ =>
            {
                hooksCalled.Add("session_end");
            };
            hooks.OnErrorOccurred = async _ =>
            {
                hooksCalled.Add("error");
                return new ErrorOccurredOutput { ErrorHandling = "retry" };
            };
        }).Build();

        var hooksConfig = config.Agents[0].Hooks!;

        // Act - call each hook
        hooksConfig.OnPreToolUse!(new PreToolUseInput
        {
            ToolName = "test",
            ToolArgs = new Dictionary<string, object?>()
        }).GetAwaiter().GetResult();

        hooksConfig.OnPostToolUse!(new PostToolUseInput { ToolName = "test" })
            .GetAwaiter().GetResult();

        hooksConfig.OnUserPromptSubmitted!(new UserPromptSubmittedInput { Prompt = "test" })
            .GetAwaiter().GetResult();

        hooksConfig.OnSessionStart!(new SessionStartInput { Source = "new" })
            .GetAwaiter().GetResult();

        hooksConfig.OnSessionEnd!(new SessionEndInput { Reason = "completed" })
            .GetAwaiter().GetResult();

        hooksConfig.OnErrorOccurred!(new ErrorOccurredInput
        {
            Error = "test",
            ErrorContext = "test"
        }).GetAwaiter().GetResult();

        // Assert
        hooksCalled.Should().HaveCount(6);
        hooksCalled.Should().Contain("pre_tool");
        hooksCalled.Should().Contain("post_tool");
        hooksCalled.Should().Contain("user_prompt");
        hooksCalled.Should().Contain("session_start");
        hooksCalled.Should().Contain("session_end");
        hooksCalled.Should().Contain("error");
    }

    [Fact]
    public void PartialHooks_ShouldLeaveOthersNull()
    {
        // Arrange
        var config = CreateConfigWithHooks(configureHooks: hooks =>
        {
            hooks.OnPreToolUse = async _ => new PreToolUseOutput { PermissionDecision = "allow" };
            // Only configuring OnPreToolUse
        }).Build();

        var hooksConfig = config.Agents[0].Hooks!;

        // Assert
        hooksConfig.OnPreToolUse.Should().NotBeNull();
        hooksConfig.OnPostToolUse.Should().BeNull();
        hooksConfig.OnUserPromptSubmitted.Should().BeNull();
        hooksConfig.OnSessionStart.Should().BeNull();
        hooksConfig.OnSessionEnd.Should().BeNull();
        hooksConfig.OnErrorOccurred.Should().BeNull();
    }

    #endregion
}
