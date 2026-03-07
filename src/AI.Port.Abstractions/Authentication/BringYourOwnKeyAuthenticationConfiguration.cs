namespace AI.Port.Abstractions.Authentication;

/// <summary>
/// Authentication configuration for bring-your-own-key (BYOK) scenarios.
/// </summary>
public sealed class BringYourOwnKeyAuthenticationConfiguration : AuthenticationConfiguration
{
    /// <inheritdoc />
    public override AuthenticationType Type => AuthenticationType.BringYourOwnKey;

    /// <summary>
    /// Gets or sets the provider type (e.g., "openai", "azure", "anthropic").
    /// </summary>
    public required string ProviderType { get; set; }

    /// <summary>
    /// Gets or sets the base URL for the API.
    /// </summary>
    public required string BaseUrl { get; set; }

    /// <summary>
    /// Gets or sets the API key for authentication.
    /// </summary>
    public required string ApiKey { get; set; }

    /// <summary>
    /// Creates a new BYOK configuration for OpenAI.
    /// </summary>
    /// <param name="apiKey">The OpenAI API key.</param>
    /// <param name="baseUrl">Optional custom base URL. Defaults to OpenAI's API.</param>
    public static BringYourOwnKeyAuthenticationConfiguration OpenAI(string apiKey, string? baseUrl = null) => new()
    {
        ProviderType = "openai",
        BaseUrl = baseUrl ?? "https://api.openai.com/v1",
        ApiKey = apiKey
    };

    /// <summary>
    /// Creates a new BYOK configuration for Azure OpenAI.
    /// </summary>
    /// <param name="baseUrl">The Azure OpenAI endpoint URL.</param>
    /// <param name="apiKey">The Azure OpenAI API key.</param>
    public static BringYourOwnKeyAuthenticationConfiguration AzureOpenAI(string baseUrl, string apiKey) => new()
    {
        ProviderType = "azure",
        BaseUrl = baseUrl,
        ApiKey = apiKey
    };

    /// <summary>
    /// Creates a new BYOK configuration for Anthropic.
    /// </summary>
    /// <param name="apiKey">The Anthropic API key.</param>
    /// <param name="baseUrl">Optional custom base URL.</param>
    public static BringYourOwnKeyAuthenticationConfiguration Anthropic(string apiKey, string? baseUrl = null) => new()
    {
        ProviderType = "anthropic",
        BaseUrl = baseUrl ?? "https://api.anthropic.com",
        ApiKey = apiKey
    };

    /// <summary>
    /// Creates a new custom BYOK configuration.
    /// </summary>
    /// <param name="providerType">The provider type identifier.</param>
    /// <param name="baseUrl">The API base URL.</param>
    /// <param name="apiKey">The API key.</param>
    public static BringYourOwnKeyAuthenticationConfiguration Custom(string providerType, string baseUrl, string apiKey) => new()
    {
        ProviderType = providerType,
        BaseUrl = baseUrl,
        ApiKey = apiKey
    };
}
