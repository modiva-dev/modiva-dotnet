# Modiva .NET SDK

Official .NET SDK for the [Modiva](https://modiva.ai) API — one typed client for
94 social & ads integrations, with auth, retries, pagination, idempotency and
webhook verification handled for you.

- Target framework: `net8.0`, C# 12, nullable enabled
- Zero third-party dependencies (just `HttpClient` + `System.Text.Json`)

## Install

```bash
dotnet add package Modiva
```

## Authentication

The client needs an API key (an MCP key or an OAuth 2.1 access token). Pass it
explicitly or set the `MODIVA_API_KEY` environment variable. The base URL
defaults to `https://modiva.ai/api/sdk` and can be overridden via the
`MODIVA_BASE_URL` environment variable or `ModivaOptions.BaseUrl`.

```csharp
using Modiva;

// From an explicit key:
using var modiva = new ModivaClient(new ModivaOptions { ApiKey = "mk_live_..." });

// Or, reading MODIVA_API_KEY from the environment:
using var modiva = new ModivaClient();
```

`ModivaOptions` also exposes `Timeout` (default 30s), `MaxRetries` (default 2)
and an optional `HttpClient` you can supply for connection pooling or testing.

## Quickstart

```csharp
using Modiva;

using var modiva = new ModivaClient(new ModivaOptions { ApiKey = "mk_live_..." });

// List connected accounts
var connections = await modiva.Connections.ListAsync();

// Publish a post (idempotent — safe to retry)
var post = await modiva.Social.Posts.CreateAsync(new CreatePostParams
{
    ConnectionId = connections[0].Id,
    Text = "Hello from the Modiva .NET SDK!",
});

// Generate a hosted OAuth connect URL for one of your users
var connect = await modiva.Connections.CreateUrlAsync("instagram", redirectUri: "https://app/callback");
Console.WriteLine(connect.Url);

// Execute any tool across the integration surface
var result = await modiva.Tools.ExecuteAsync("youtube", "list_videos",
    connectionId: connections[0].Id,
    parameters: new Dictionary<string, object?> { ["limit"] = 10 });
```

### Resources

```csharp
modiva.Connections.ListAsync();                 // IReadOnlyList<Connection>
modiva.Connections.GetAsync(id);
modiva.Connections.DeleteAsync(id);
modiva.Connections.CreateUrlAsync(slug, redirectUri);

modiva.Social.Posts.CreateAsync(parameters);
modiva.Social.Posts.ListAsync();
modiva.Social.Posts.GetAsync(id);
modiva.Social.Posts.DeleteAsync(id);
modiva.Social.Comments.ListAsync(target);
modiva.Social.Comments.ReplyAsync(commentId, text);
modiva.Social.Messages.ListAsync(target);
modiva.Social.Messages.SendAsync(threadId, text, target);
modiva.Social.Analytics.AccountAsync(target);

modiva.Tools.ListAsync();
modiva.Tools.ExecuteAsync(integration, tool);
```

### Pagination

List calls return the first page directly. To walk every page lazily, use the
`ListAllAsync` auto-pager, which returns an `IAsyncEnumerable<T>`:

```csharp
await foreach (var post in modiva.Social.Posts.ListAllAsync())
{
    Console.WriteLine(post.Id);
}
```

## Errors

On failure the SDK throws a typed exception derived from `ModivaException`. Each
carries `Status`, `Code`, `Message`, `Details` and `RequestId` (from the
`x-request-id` response header).

| HTTP  | Exception                 |
|-------|---------------------------|
| 400   | `BadRequestException`     |
| 401   | `AuthenticationException` |
| 403   | `PermissionException`     |
| 404   | `NotFoundException`       |
| 409   | `ConflictException`       |
| 429   | `RateLimitException` (also exposes `RetryAfter`) |
| 5xx   | `ServerException`         |
| transport | `ConnectionException` |

```csharp
try
{
    await modiva.Connections.GetAsync("missing");
}
catch (NotFoundException ex)
{
    Console.WriteLine($"{ex.Code}: {ex.Message} (request {ex.RequestId})");
}
catch (RateLimitException ex)
{
    Console.WriteLine($"Rate limited; retry after {ex.RetryAfter}");
}
```

The client automatically retries `429` and `5xx` responses (and transport
errors) up to `MaxRetries` times with exponential backoff, honoring the
`Retry-After` header. `POST` create calls send an `Idempotency-Key` so retries
are safe.

## Webhooks

Verify inbound deliveries with the static `Webhooks` class. Pass the **raw**
request body exactly as received — do not re-serialize it. The signature header
is `t=<unixSeconds>,v1=<hex>` and is rejected when older than 5 minutes
(configurable) or when the HMAC does not match (constant-time comparison).

```csharp
using Modiva;

// Boolean verification:
bool ok = Webhooks.Verify(rawBody, request.Headers["Modiva-Signature"], endpointSecret);

// Verify + parse in one call (throws ModivaException on a bad signature):
WebhookEvent ev = Webhooks.ConstructEvent(rawBody, signatureHeader, endpointSecret);
Console.WriteLine($"{ev.Type} @ {ev.CreatedAt}");
```

## License

MIT © Modiva 2026
