namespace Modiva;

/// <summary>
/// The Modiva client. One typed entry point for 94 social &amp; ads integrations:
/// auth, retries, pagination, idempotency and the full tool surface, handled.
/// </summary>
/// <example>
/// <code>
/// var modiva = new ModivaClient(new ModivaOptions { ApiKey = "..." });
/// var connections = await modiva.Connections.ListAsync();
/// </code>
/// </example>
public sealed class ModivaClient : IDisposable
{
    private readonly HttpTransport _http;

    /// <summary>Manage connected accounts.</summary>
    public ConnectionsResource Connections { get; }

    /// <summary>Posts, comments, messages and analytics.</summary>
    public SocialResource Social { get; }

    /// <summary>Generic per-integration tool surface.</summary>
    public ToolsResource Tools { get; }

    /// <summary>
    /// Create a client. When <paramref name="options"/> is null, configuration is
    /// read entirely from environment variables (<c>MODIVA_API_KEY</c>,
    /// <c>MODIVA_BASE_URL</c>).
    /// </summary>
    public ModivaClient(ModivaOptions? options = null)
    {
        _http = new HttpTransport(options ?? new ModivaOptions());
        Connections = new ConnectionsResource(_http);
        Social = new SocialResource(_http);
        Tools = new ToolsResource(_http);
    }

    /// <summary>Convenience overload: create a client from an API key alone.</summary>
    public ModivaClient(string apiKey) : this(new ModivaOptions { ApiKey = apiKey }) { }

    /// <summary>Releases the internally owned <see cref="HttpClient"/>, if any.</summary>
    public void Dispose() => _http.Dispose();
}
