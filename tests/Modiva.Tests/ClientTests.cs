using System.Net;
using Xunit;

namespace Modiva.Tests;

public class ClientTests
{
    private static ModivaClient ClientWith(StubHandler handler) =>
        new(new ModivaOptions
        {
            ApiKey = "test-key",
            BaseUrl = "https://api.example.test",
            MaxRetries = 2,
            HttpClient = new HttpClient(handler),
        });

    [Fact]
    public async Task SendsBearerAuthHeader()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.OK, """{"data":[]}""");
        using var client = ClientWith(handler);

        await client.Connections.ListAsync();

        var req = Assert.Single(handler.Requests);
        Assert.Equal("Bearer test-key", req.Authorization);
        Assert.Equal("/api/v1/connections", req.Uri.AbsolutePath);
    }

    [Fact]
    public async Task ListAsyncDeserializesData()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.OK,
                """{"data":[{"id":"c_1","integrationSlug":"x","status":"connected"}]}""");
        using var client = ClientWith(handler);

        var connections = await client.Connections.ListAsync();

        var conn = Assert.Single(connections);
        Assert.Equal("c_1", conn.Id);
        Assert.Equal("connected", conn.Status);
    }

    [Fact]
    public async Task CreateUrlSendsIdempotencyKeyAndBody()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.OK, """{"data":{"url":"https://connect.example/x"}}""");
        using var client = ClientWith(handler);

        var result = await client.Connections.CreateUrlAsync("instagram", "https://app/cb");

        Assert.Equal("https://connect.example/x", result.Url);
        var req = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.False(string.IsNullOrWhiteSpace(req.IdempotencyKey));
        Assert.True(Guid.TryParse(req.IdempotencyKey, out _));
        Assert.Contains("\"integrationSlug\":\"instagram\"", req.Body);
        Assert.Contains("\"redirectUri\":\"https://app/cb\"", req.Body);
    }

    [Fact]
    public async Task CreatePostSendsIdempotencyKey()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.OK,
                """{"data":{"id":"p_1","connectionId":"c_1","integrationSlug":"x","status":"published"}}""");
        using var client = ClientWith(handler);

        var post = await client.Social.Posts.CreateAsync(new CreatePostParams
        {
            ConnectionId = "c_1",
            Text = "hello",
        });

        Assert.Equal("p_1", post.Id);
        var req = Assert.Single(handler.Requests);
        Assert.False(string.IsNullOrWhiteSpace(req.IdempotencyKey));
        Assert.Contains("\"text\":\"hello\"", req.Body);
    }

    [Fact]
    public async Task NotFoundMapsToNotFoundException()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.NotFound,
                """{"error":{"code":"NOT_FOUND","message":"No such connection"}}""",
                res => res.Headers.TryAddWithoutValidation("x-request-id", "req_123"));
        using var client = ClientWith(handler);

        var ex = await Assert.ThrowsAsync<NotFoundException>(() => client.Connections.GetAsync("missing"));
        Assert.Equal(404, ex.Status);
        Assert.Equal("NOT_FOUND", ex.Code);
        Assert.Equal("No such connection", ex.Message);
        Assert.Equal("req_123", ex.RequestId);
    }

    [Fact]
    public async Task BadRequestDoesNotRetry()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.BadRequest, """{"error":{"code":"VALIDATION_ERROR","message":"bad"}}""");
        using var client = ClientWith(handler);

        await Assert.ThrowsAsync<BadRequestException>(() => client.Connections.GetAsync("x"));
        Assert.Single(handler.Requests); // no retry on 400
    }

    [Fact]
    public async Task RateLimitRetriesThenSucceeds()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.TooManyRequests, """{"error":{"code":"RATE_LIMITED","message":"slow down"}}""",
                res => res.Headers.TryAddWithoutValidation("Retry-After", "0"))
            .EnqueueJson(HttpStatusCode.OK, """{"data":{"id":"c_1","integrationSlug":"x","status":"connected"}}""");
        using var client = ClientWith(handler);

        var conn = await client.Connections.GetAsync("c_1");

        Assert.Equal("c_1", conn.Id);
        Assert.Equal(2, handler.Requests.Count); // 429 then 200
    }

    [Fact]
    public async Task ServerErrorExhaustsRetriesThenThrows()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.InternalServerError, """{"error":{"code":"INTERNAL_ERROR","message":"boom"}}""",
                res => res.Headers.TryAddWithoutValidation("Retry-After", "0"))
            .EnqueueJson(HttpStatusCode.InternalServerError, """{"error":{"code":"INTERNAL_ERROR","message":"boom"}}""",
                res => res.Headers.TryAddWithoutValidation("Retry-After", "0"))
            .EnqueueJson(HttpStatusCode.InternalServerError, """{"error":{"code":"INTERNAL_ERROR","message":"boom"}}""",
                res => res.Headers.TryAddWithoutValidation("Retry-After", "0"));
        using var client = ClientWith(handler);

        await Assert.ThrowsAsync<ServerException>(() => client.Connections.GetAsync("c_1"));
        Assert.Equal(3, handler.Requests.Count); // initial + 2 retries
    }

    [Fact]
    public async Task RateLimitExceptionCarriesRetryAfter()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.TooManyRequests, """{"error":{"code":"RATE_LIMITED","message":"slow"}}""",
                res => res.Headers.TryAddWithoutValidation("Retry-After", "7"))
            .EnqueueJson(HttpStatusCode.TooManyRequests, """{"error":{"code":"RATE_LIMITED","message":"slow"}}""",
                res => res.Headers.TryAddWithoutValidation("Retry-After", "7"))
            .EnqueueJson(HttpStatusCode.TooManyRequests, """{"error":{"code":"RATE_LIMITED","message":"slow"}}""",
                res => res.Headers.TryAddWithoutValidation("Retry-After", "7"));
        using var client = ClientWith(handler);

        var ex = await Assert.ThrowsAsync<RateLimitException>(() => client.Connections.GetAsync("c_1"));
        Assert.Equal(TimeSpan.FromSeconds(7), ex.RetryAfter);
    }

    [Fact]
    public async Task ListAllAsyncWalksPages()
    {
        var handler = new StubHandler()
            .EnqueueJson(HttpStatusCode.OK,
                """{"data":[{"id":"c_1","integrationSlug":"x","status":"connected"}],"meta":{"page":1,"pageSize":1,"total":2,"totalPages":2}}""")
            .EnqueueJson(HttpStatusCode.OK,
                """{"data":[{"id":"c_2","integrationSlug":"x","status":"connected"}],"meta":{"page":2,"pageSize":1,"total":2,"totalPages":2}}""");
        using var client = ClientWith(handler);

        var ids = new List<string>();
        await foreach (var c in client.Connections.ListAllAsync())
            ids.Add(c.Id);

        Assert.Equal(new[] { "c_1", "c_2" }, ids);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("page=1", handler.Requests[0].Uri.Query);
        Assert.Contains("page=2", handler.Requests[1].Uri.Query);
    }

    [Fact]
    public void MissingApiKeyThrows()
    {
        var prior = Environment.GetEnvironmentVariable("MODIVA_API_KEY");
        Environment.SetEnvironmentVariable("MODIVA_API_KEY", null);
        try
        {
            Assert.Throws<ArgumentException>(() => new ModivaClient(new ModivaOptions { ApiKey = null }));
        }
        finally
        {
            Environment.SetEnvironmentVariable("MODIVA_API_KEY", prior);
        }
    }
}
