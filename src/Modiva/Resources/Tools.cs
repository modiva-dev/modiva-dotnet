using System.Text.Json.Serialization;

namespace Modiva;

/// <summary>
/// Generic access to the full per-integration tool surface (100+ tools across
/// every connected integration) without hand-typing each one.
/// </summary>
public sealed class ToolsResource
{
    private readonly HttpTransport _http;
    internal ToolsResource(HttpTransport http) => _http = http;

    /// <summary>List every tool available to your connected integrations.</summary>
    public Task<IReadOnlyList<Tool>> ListAsync(CancellationToken cancellationToken = default) =>
        _http.RequestAsync<IReadOnlyList<Tool>>(HttpMethod.Get, "tools", cancellationToken: cancellationToken);

    /// <summary>Execute a tool against a connected integration. Idempotent.</summary>
    public Task<ToolResult> ExecuteAsync(
        string integration,
        string tool,
        string? connectionId = null,
        IReadOnlyDictionary<string, object?>? parameters = null,
        CancellationToken cancellationToken = default)
    {
        var body = new ExecuteBody { ConnectionId = connectionId, Params = parameters };
        return _http.RequestAsync<ToolResult>(HttpMethod.Post,
            $"tools/{Uri.EscapeDataString(integration)}/{Uri.EscapeDataString(tool)}",
            new RequestOptions { Body = body, IdempotencyKey = RequestOptions.GenerateKey },
            cancellationToken);
    }

    private sealed class ExecuteBody
    {
        [JsonPropertyName("connectionId")] public string? ConnectionId { get; init; }
        [JsonPropertyName("params")] public IReadOnlyDictionary<string, object?>? Params { get; init; }
    }
}
