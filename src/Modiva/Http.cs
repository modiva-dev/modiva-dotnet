using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Modiva;

/// <summary>Per-request options understood by <see cref="HttpTransport"/>.</summary>
internal sealed class RequestOptions
{
    public IReadOnlyDictionary<string, string?>? Query { get; init; }
    public object? Body { get; init; }

    /// <summary>
    /// When non-null on a POST the request becomes retry-safe and sends an
    /// <c>Idempotency-Key</c>. Use <see cref="GenerateKey"/> to auto-generate.
    /// </summary>
    public string? IdempotencyKey { get; init; }

    /// <summary>Sentinel meaning "generate a UUID idempotency key".</summary>
    public const string GenerateKey = "__generate__";
}

/// <summary>
/// The transport core: builds requests, applies auth, serializes/deserializes
/// envelopes, retries on transient failures and maps errors to typed exceptions.
/// </summary>
internal sealed class HttpTransport : IDisposable
{
    private static readonly HashSet<string> RetryableMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "DELETE" };

    private readonly HttpClient _http;
    private readonly bool _ownsHttp;
    private readonly string _apiKey;
    private readonly Uri _baseUri;
    private readonly int _maxRetries;

    public HttpTransport(ModivaOptions options)
    {
        var apiKey = options.ApiKey ?? Environment.GetEnvironmentVariable("MODIVA_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException(
                "Missing Modiva API key. Set ModivaOptions.ApiKey or the MODIVA_API_KEY environment variable.",
                nameof(options));
        }
        _apiKey = apiKey;

        var rawBase = options.BaseUrl
            ?? Environment.GetEnvironmentVariable("MODIVA_BASE_URL")
            ?? "https://modiva.ai/api/sdk";
        _baseUri = new Uri(rawBase.TrimEnd('/') + "/api/v1/");

        _maxRetries = Math.Max(0, options.MaxRetries);

        if (options.HttpClient is not null)
        {
            _http = options.HttpClient;
            _ownsHttp = false;
        }
        else
        {
            _http = new HttpClient { Timeout = options.Timeout };
            _ownsHttp = true;
        }
    }

    /// <summary>Make a request and return the <c>data</c> field of the envelope.</summary>
    public async Task<T> RequestAsync<T>(HttpMethod method, string path, RequestOptions? options = null, CancellationToken cancellationToken = default)
    {
        var env = await RequestEnvelopeAsync<T>(method, path, options, cancellationToken).ConfigureAwait(false);
        return env.Data!;
    }

    /// <summary>Make a request and return the full <c>{ data, meta }</c> envelope.</summary>
    public async Task<ApiEnvelope<T>> RequestEnvelopeAsync<T>(HttpMethod method, string path, RequestOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new RequestOptions();
        var uri = BuildUri(path, options.Query);

        var idempotencyKey = options.IdempotencyKey switch
        {
            RequestOptions.GenerateKey => Guid.NewGuid().ToString(),
            var k => k,
        };

        var retryable = RetryableMethods.Contains(method.Method)
            || (HttpMethod.Post.Equals(method) && idempotencyKey is not null);

        var attempt = 0;
        while (true)
        {
            HttpResponseMessage response;
            try
            {
                using var request = BuildRequest(method, uri, options.Body, idempotencyKey);
                response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                // Transport failure (or timeout): retry if we can, else wrap.
                if (retryable && attempt < _maxRetries)
                {
                    attempt++;
                    await Task.Delay(Backoff(attempt), cancellationToken).ConfigureAwait(false);
                    continue;
                }
                throw new ConnectionException($"Request to {method.Method} {path} failed: {ex.Message}", ex);
            }

            using (response)
            {
                var requestId = FirstHeader(response, "x-request-id");

                if (response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == HttpStatusCode.NoContent)
                        return new ApiEnvelope<T>();

                    var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                    var env = await JsonSerializer.DeserializeAsync<ApiEnvelope<T>>(stream, ModivaJson.Options, cancellationToken)
                        .ConfigureAwait(false);
                    return env ?? new ApiEnvelope<T>();
                }

                var status = (int)response.StatusCode;
                var retryAfter = ParseRetryAfter(response);

                if (retryable && ShouldRetryStatus(status) && attempt < _maxRetries)
                {
                    attempt++;
                    await Task.Delay(Backoff(attempt, retryAfter), cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                throw ErrorMapper.FromResponse(status, body, requestId, retryAfter);
            }
        }
    }

    private Uri BuildUri(string path, IReadOnlyDictionary<string, string?>? query)
    {
        // path is relative to the "/api/v1/" base; strip any leading slash.
        var builder = new UriBuilder(new Uri(_baseUri, path.TrimStart('/')));
        if (query is { Count: > 0 })
        {
            var sb = new StringBuilder();
            foreach (var (key, value) in query)
            {
                if (value is null) continue;
                if (sb.Length > 0) sb.Append('&');
                sb.Append(Uri.EscapeDataString(key)).Append('=').Append(Uri.EscapeDataString(value));
            }
            builder.Query = sb.ToString();
        }
        return builder.Uri;
    }

    private HttpRequestMessage BuildRequest(HttpMethod method, Uri uri, object? body, string? idempotencyKey)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (idempotencyKey is not null)
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);

        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body, body.GetType(), ModivaJson.Options);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return request;
    }

    private static string? FirstHeader(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

    private static bool ShouldRetryStatus(int status) => status == 429 || status >= 500;

    private static TimeSpan? ParseRetryAfter(HttpResponseMessage response)
    {
        var ra = response.Headers.RetryAfter;
        if (ra is null) return null;
        if (ra.Delta is { } delta) return delta;
        if (ra.Date is { } date)
        {
            var diff = date - DateTimeOffset.UtcNow;
            return diff > TimeSpan.Zero ? diff : TimeSpan.Zero;
        }
        return null;
    }

    private static TimeSpan Backoff(int attempt, TimeSpan? retryAfter = null)
    {
        if (retryAfter is { } ra) return ra;
        var baseMs = Math.Min(1000 * Math.Pow(2, attempt - 1), 8000);
        var jitter = Random.Shared.Next(0, 250);
        return TimeSpan.FromMilliseconds(baseMs + jitter);
    }

    public void Dispose()
    {
        if (_ownsHttp) _http.Dispose();
    }
}
