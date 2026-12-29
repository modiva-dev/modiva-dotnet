namespace Modiva;

/// <summary>
/// Configuration for a <see cref="ModivaClient"/>. Any value left unset falls
/// back to the corresponding environment variable (where one exists) or the
/// documented default.
/// </summary>
public sealed class ModivaOptions
{
    /// <summary>
    /// The Modiva API key (an MCP key or an OAuth 2.1 access token). When null,
    /// the client reads the <c>MODIVA_API_KEY</c> environment variable.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Base URL of the API, without the version prefix. When null, the client
    /// reads <c>MODIVA_BASE_URL</c> and otherwise defaults to
    /// <c>https://modiva.ai/api/sdk</c>. The versioned <c>/api/v1</c> prefix is
    /// always appended automatically.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>Per-request timeout. Defaults to 30 seconds.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Maximum number of automatic retries on <c>429</c>/<c>5xx</c>/transport
    /// errors. Defaults to <c>2</c>.
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// Optional custom <see cref="System.Net.Http.HttpClient"/>. When supplied
    /// the SDK uses it as-is and does not dispose it; otherwise the client owns
    /// an internal instance.
    /// </summary>
    public HttpClient? HttpClient { get; set; }
}
