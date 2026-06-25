using System.Text.Json;
using System.Text.Json.Serialization;

namespace Modiva;

/// <summary>Pagination metadata returned alongside list responses.</summary>
public sealed class PaginationMeta
{
    /// <summary>The page number contained in this response (1-based).</summary>
    [JsonPropertyName("page")] public int Page { get; init; }

    /// <summary>Number of items per page.</summary>
    [JsonPropertyName("pageSize")] public int PageSize { get; init; }

    /// <summary>Total number of items across every page.</summary>
    [JsonPropertyName("total")] public int Total { get; init; }

    /// <summary>Total number of pages.</summary>
    [JsonPropertyName("totalPages")] public int TotalPages { get; init; }
}

/// <summary>The standard <c>{ data, meta? }</c> response envelope.</summary>
/// <typeparam name="T">Type of the <c>data</c> payload.</typeparam>
public sealed class ApiEnvelope<T>
{
    /// <summary>The response payload.</summary>
    [JsonPropertyName("data")] public T? Data { get; init; }

    /// <summary>Pagination metadata, present on paged list endpoints.</summary>
    [JsonPropertyName("meta")] public PaginationMeta? Meta { get; init; }
}

/// <summary>A connected social or ads account.</summary>
public sealed class Connection
{
    /// <summary>Stable identifier for the connection.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";

    /// <summary>Slug of the integration this account belongs to.</summary>
    [JsonPropertyName("integrationSlug")] public string IntegrationSlug { get; init; } = "";

    /// <summary>Provider-side account identifier, when known.</summary>
    [JsonPropertyName("externalAccountId")] public string? ExternalAccountId { get; init; }

    /// <summary>Lifecycle state: <c>connected</c>, <c>revoked</c>, <c>error</c> or <c>pending</c>.</summary>
    [JsonPropertyName("status")] public string Status { get; init; } = "";

    /// <summary>OAuth scopes granted to the connection.</summary>
    [JsonPropertyName("scopes")] public IReadOnlyList<string>? Scopes { get; init; }

    /// <summary>When the connection was created (ISO-8601).</summary>
    [JsonPropertyName("createdAt")] public string? CreatedAt { get; init; }
}

/// <summary>Result of deleting a resource.</summary>
public sealed class DeleteResult
{
    /// <summary>Identifier of the deleted resource.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";

    /// <summary>Whether the resource was deleted.</summary>
    [JsonPropertyName("deleted")] public bool Deleted { get; init; }
}

/// <summary>A hosted OAuth connect URL.</summary>
public sealed class ConnectUrl
{
    /// <summary>The URL to redirect the end user to.</summary>
    [JsonPropertyName("url")] public string Url { get; init; } = "";
}

/// <summary>A social post (draft, scheduled or published).</summary>
public sealed class Post
{
    /// <summary>Stable identifier for the post.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";

    /// <summary>Connection the post belongs to.</summary>
    [JsonPropertyName("connectionId")] public string ConnectionId { get; init; } = "";

    /// <summary>Slug of the target integration.</summary>
    [JsonPropertyName("integrationSlug")] public string IntegrationSlug { get; init; } = "";

    /// <summary>Lifecycle state: <c>draft</c>, <c>scheduled</c>, <c>publishing</c>, <c>published</c> or <c>failed</c>.</summary>
    [JsonPropertyName("status")] public string Status { get; init; } = "";

    /// <summary>Provider-specific content payload.</summary>
    [JsonPropertyName("content")] public Dictionary<string, JsonElement>? Content { get; init; }

    /// <summary>Attached media URLs.</summary>
    [JsonPropertyName("mediaUrls")] public IReadOnlyList<string>? MediaUrls { get; init; }

    /// <summary>When the post is scheduled to publish (ISO-8601), if any.</summary>
    [JsonPropertyName("scheduledAt")] public string? ScheduledAt { get; init; }

    /// <summary>When the post was published (ISO-8601), if any.</summary>
    [JsonPropertyName("publishedAt")] public string? PublishedAt { get; init; }

    /// <summary>Provider-side identifier of the published post.</summary>
    [JsonPropertyName("externalId")] public string? ExternalId { get; init; }

    /// <summary>Public permalink to the published post.</summary>
    [JsonPropertyName("permalink")] public string? Permalink { get; init; }
}

/// <summary>Parameters for creating a post.</summary>
public sealed class CreatePostParams
{
    /// <summary>Connection to publish through. Required.</summary>
    [JsonPropertyName("connectionId")] public string ConnectionId { get; set; } = "";

    /// <summary>Post text/body.</summary>
    [JsonPropertyName("text")] public string? Text { get; set; }

    /// <summary>A link to attach.</summary>
    [JsonPropertyName("link")] public string? Link { get; set; }

    /// <summary>Media URLs to attach.</summary>
    [JsonPropertyName("mediaUrls")] public IReadOnlyList<string>? MediaUrls { get; set; }

    /// <summary>When set, the post is scheduled rather than published immediately (ISO-8601).</summary>
    [JsonPropertyName("scheduledAt")] public string? ScheduledAt { get; set; }

    /// <summary>Provider-specific options.</summary>
    [JsonPropertyName("options")] public Dictionary<string, object?>? Options { get; set; }
}

/// <summary>Identifies a target integration (and optionally a specific connection).</summary>
public sealed class TargetParams
{
    /// <summary>Slug of the integration to target. Required.</summary>
    public string IntegrationSlug { get; set; } = "";

    /// <summary>A specific connection within the integration.</summary>
    public string? ConnectionId { get; set; }
}

/// <summary>Describes a single executable tool exposed by an integration.</summary>
public sealed class Tool
{
    /// <summary>Slug of the integration that owns the tool.</summary>
    [JsonPropertyName("integrationSlug")] public string IntegrationSlug { get; init; } = "";

    /// <summary>Name of the tool.</summary>
    [JsonPropertyName("toolName")] public string ToolName { get; init; } = "";

    /// <summary>Human-readable description.</summary>
    [JsonPropertyName("description")] public string Description { get; init; } = "";

    /// <summary>JSON-schema-like parameter definition.</summary>
    [JsonPropertyName("parameters")] public Dictionary<string, JsonElement>? Parameters { get; init; }
}

/// <summary>Result of executing a tool against an integration.</summary>
public sealed class ToolResult
{
    /// <summary>Whether the tool call succeeded.</summary>
    [JsonPropertyName("success")] public bool Success { get; init; }

    /// <summary>Raw tool output, shape depends on the tool.</summary>
    [JsonPropertyName("data")] public JsonElement? Data { get; init; }

    /// <summary>Error message when <see cref="Success"/> is false.</summary>
    [JsonPropertyName("error")] public string? Error { get; init; }
}

/// <summary>A webhook event delivered to your endpoint.</summary>
public sealed class WebhookEvent
{
    /// <summary>Unique event identifier.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";

    /// <summary>Event type, e.g. <c>post.published</c> or <c>message.received</c>.</summary>
    [JsonPropertyName("type")] public string Type { get; init; } = "";

    /// <summary>When the event was created (ISO-8601).</summary>
    [JsonPropertyName("createdAt")] public string CreatedAt { get; init; } = "";

    /// <summary>Event payload.</summary>
    [JsonPropertyName("data")] public JsonElement Data { get; init; }
}

/// <summary>Shared JSON serialization settings used across the SDK.</summary>
internal static class ModivaJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };
}
