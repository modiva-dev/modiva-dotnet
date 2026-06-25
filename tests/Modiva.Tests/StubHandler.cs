using System.Net;

namespace Modiva.Tests;

/// <summary>
/// A scriptable <see cref="HttpMessageHandler"/> for tests. Each call to the
/// handler pops the next queued responder, recording the request first so tests
/// can assert on headers and bodies.
/// </summary>
public sealed class StubHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responders = new();

    /// <summary>Every request the handler saw, in order.</summary>
    public List<RecordedRequest> Requests { get; } = new();

    public StubHandler Enqueue(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responders.Enqueue(responder);
        return this;
    }

    /// <summary>Queue a JSON response with the given status code.</summary>
    public StubHandler EnqueueJson(HttpStatusCode status, string json, Action<HttpResponseMessage>? configure = null) =>
        Enqueue(_ =>
        {
            var res = new HttpResponseMessage(status)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            configure?.Invoke(res);
            return res;
        });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new RecordedRequest(
            request.Method,
            request.RequestUri!,
            request.Headers.Authorization?.ToString(),
            request.Headers.TryGetValues("Idempotency-Key", out var keys) ? keys.FirstOrDefault() : null,
            body));

        if (_responders.Count == 0)
            throw new InvalidOperationException($"No stubbed response for {request.Method} {request.RequestUri}");

        return _responders.Dequeue()(request);
    }
}

public sealed record RecordedRequest(
    HttpMethod Method,
    Uri Uri,
    string? Authorization,
    string? IdempotencyKey,
    string? Body);
