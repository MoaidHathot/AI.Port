namespace AI.Port.Abstractions.Authentication;

/// <summary>
/// Authentication configuration for using GitHub.com authentication.
/// </summary>
public sealed class GitHubAuthenticationConfiguration : AuthenticationConfiguration
{
    /// <inheritdoc />
    public override AuthenticationType Type => AuthenticationType.GitHub;

    /// <summary>
    /// Gets or sets the GitHub token for authentication.
    /// When provided, takes priority over logged-in user authentication.
    /// </summary>
    public string? GitHubToken { get; set; }

    /// <summary>
    /// Gets or sets whether to use the logged-in user for authentication.
    /// Default is true, but false when <see cref="GitHubToken"/> is provided.
    /// </summary>
    public bool UseLoggedInUser { get; set; } = true;

    /// <summary>
    /// Creates a new instance using the logged-in user.
    /// </summary>
    public static GitHubAuthenticationConfiguration UseLoggedIn() => new() { UseLoggedInUser = true };

    /// <summary>
    /// Creates a new instance using a GitHub token.
    /// </summary>
    /// <param name="token">The GitHub token.</param>
    public static GitHubAuthenticationConfiguration WithToken(string token) => new()
    {
        GitHubToken = token,
        UseLoggedInUser = false
    };
}
