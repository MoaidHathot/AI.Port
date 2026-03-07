using System.Reflection;

namespace AI.Port.Abstractions.Tools;

/// <summary>
/// Configuration for an AI function tool.
/// </summary>
public sealed class AIFunctionConfiguration : ToolConfiguration
{
    /// <inheritdoc />
    public override ToolConfigurationType Type => ToolConfigurationType.AIFunction;

    /// <summary>
    /// Gets or sets the function name.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the function description.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Gets or sets the delegate to invoke.
    /// </summary>
    public required Delegate Handler { get; set; }

    /// <summary>
    /// Creates an AI function configuration from a delegate.
    /// </summary>
    /// <param name="handler">The function handler.</param>
    /// <param name="name">The function name.</param>
    /// <param name="description">The function description.</param>
    public static AIFunctionConfiguration Create(Delegate handler, string name, string description) => new()
    {
        Name = name,
        Description = description,
        Handler = handler
    };

    /// <summary>
    /// Creates an AI function configuration from a typed function.
    /// </summary>
    /// <typeparam name="TResult">The return type.</typeparam>
    /// <param name="handler">The function handler.</param>
    /// <param name="name">The function name.</param>
    /// <param name="description">The function description.</param>
    public static AIFunctionConfiguration Create<TResult>(Func<TResult> handler, string name, string description) => new()
    {
        Name = name,
        Description = description,
        Handler = handler
    };

    /// <summary>
    /// Creates an AI function configuration from a typed function with one parameter.
    /// </summary>
    /// <typeparam name="T">The parameter type.</typeparam>
    /// <typeparam name="TResult">The return type.</typeparam>
    /// <param name="handler">The function handler.</param>
    /// <param name="name">The function name.</param>
    /// <param name="description">The function description.</param>
    public static AIFunctionConfiguration Create<T, TResult>(Func<T, TResult> handler, string name, string description) => new()
    {
        Name = name,
        Description = description,
        Handler = handler
    };

    /// <summary>
    /// Creates an AI function configuration from an async typed function with one parameter.
    /// </summary>
    /// <typeparam name="T">The parameter type.</typeparam>
    /// <typeparam name="TResult">The return type.</typeparam>
    /// <param name="handler">The async function handler.</param>
    /// <param name="name">The function name.</param>
    /// <param name="description">The function description.</param>
    public static AIFunctionConfiguration Create<T, TResult>(Func<T, Task<TResult>> handler, string name, string description) => new()
    {
        Name = name,
        Description = description,
        Handler = handler
    };
}
