namespace Modiva;

/// <summary>Manage connected social and ads accounts.</summary>
public sealed class ConnectionsResource
{
    private readonly HttpTransport _http;

    internal ConnectionsResource(HttpTransport http) => _http = http;

    /// <summary>List connected accounts (first page).</summary>
    public Task<IReadOnlyList<Connection>> ListAsync(CancellationToken cancellationToken = default) =>
        _http.RequestAsync<IReadOnlyList<Connection>>(HttpMethod.Get, "connections", cancellationToken: cancellationToken);

    /// <summary>Iterate every connection across all pages.</summary>
    public IAsyncEnumerable<Connection> ListAllAsync(CancellationToken cancellationToken = default) =>
        Paginator.PaginateAsync<Connection>(_http, "connections", null, cancellationToken);

    /// <summary>Get a single connection by id.</summary>
    public Task<Connection> GetAsync(string id, CancellationToken cancellationToken = default) =>
        _http.RequestAsync<Connection>(HttpMethod.Get, $"connections/{Uri.EscapeDataString(id)}", cancellationToken: cancellationToken);

    /// <summary>Disconnect an account.</summary>
    public Task<DeleteResult> DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        _http.RequestAsync<DeleteResult>(HttpMethod.Delete, $"connections/{Uri.EscapeDataString(id)}", cancellationToken: cancellationToken);

    /// <summary>Generate a hosted OAuth connect URL for one of your users. Idempotent.</summary>
    public Task<ConnectUrl> CreateUrlAsync(string integrationSlug, string? redirectUri = null, CancellationToken cancellationToken = default)
    {
        var body = new CreateUrlBody { IntegrationSlug = integrationSlug, RedirectUri = redirectUri };
        return _http.RequestAsync<ConnectUrl>(HttpMethod.Post, "connect/url",
            new RequestOptions { Body = body, IdempotencyKey = RequestOptions.GenerateKey },
            cancellationToken);
    }

    private sealed class CreateUrlBody
    {
        [System.Text.Json.Serialization.JsonPropertyName("integrationSlug")]
        public string IntegrationSlug { get; init; } = "";

        [System.Text.Json.Serialization.JsonPropertyName("redirectUri")]
        public string? RedirectUri { get; init; }
    }
}
