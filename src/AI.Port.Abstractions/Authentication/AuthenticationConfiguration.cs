namespace AI.Port.Abstractions.Authentication;

/// <summary>
/// Base class for authentication configuration.
/// </summary>
public abstract class AuthenticationConfiguration
{
    /// <summary>
    /// Gets the authentication type.
    /// </summary>
    public abstract AuthenticationType Type { get; }
}

/// <summary>
/// Specifies the type of authentication to use.
/// </summary>
public enum AuthenticationType
{
    /// <summary>
    /// Use GitHub.com authentication (logged-in user or GitHub token).
    /// </summary>
    GitHub,

    /// <summary>
    /// Bring your own key - use a custom API provider.
    /// </summary>
    BringYourOwnKey
}
