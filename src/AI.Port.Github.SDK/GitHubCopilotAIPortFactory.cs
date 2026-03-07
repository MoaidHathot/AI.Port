using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;

namespace AI.Port.Github.SDK;

/// <summary>
/// Factory for creating AI Port instances using the GitHub Copilot SDK.
/// </summary>
public sealed class GitHubCopilotAIPortFactory : IAIPortFactory
{
    /// <inheritdoc />
    public async Task<IAIPort> CreateAsync(AIPortConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var port = new GitHubCopilotAIPort(configuration);
        await port.InitializeAsync(cancellationToken);
        return port;
    }

    /// <inheritdoc />
    public Task<IAIPort> CreateAsync(Action<AIPortConfigurationBuilder> configureBuilder, CancellationToken cancellationToken = default)
    {
        var builder = new AIPortConfigurationBuilder();
        configureBuilder(builder);
        return CreateAsync(builder.Build(), cancellationToken);
    }
}
