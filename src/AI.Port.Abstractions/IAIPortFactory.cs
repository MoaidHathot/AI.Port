using AI.Port.Abstractions.Configuration;

namespace AI.Port.Abstractions;

/// <summary>
/// Factory interface for creating <see cref="IAIPort"/> instances.
/// </summary>
public interface IAIPortFactory
{
    /// <summary>
    /// Creates an AI Port instance from the provided configuration.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created AI Port instance.</returns>
    Task<IAIPort> CreateAsync(AIPortConfiguration configuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an AI Port instance using the configuration builder.
    /// </summary>
    /// <param name="configureBuilder">Action to configure the builder.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created AI Port instance.</returns>
    Task<IAIPort> CreateAsync(Action<AIPortConfigurationBuilder> configureBuilder, CancellationToken cancellationToken = default);
}
