namespace AI.Port.Abstractions.Agents;

/// <summary>
/// Represents a request for user input from the agent.
/// </summary>
public sealed class UserInputRequest
{
    /// <summary>
    /// Gets the question to ask the user.
    /// </summary>
    public required string Question { get; init; }

    /// <summary>
    /// Gets the optional list of choices for multiple choice questions.
    /// </summary>
    public IReadOnlyList<string>? Choices { get; init; }

    /// <summary>
    /// Gets whether freeform input is allowed.
    /// Default is true.
    /// </summary>
    public bool AllowFreeform { get; init; } = true;
}

/// <summary>
/// Represents the user's response to an input request.
/// </summary>
public sealed class UserInputResponse
{
    /// <summary>
    /// Gets or sets the user's answer.
    /// </summary>
    public required string Answer { get; set; }

    /// <summary>
    /// Gets or sets whether the answer was freeform (not from choices).
    /// </summary>
    public bool WasFreeform { get; set; }
}
