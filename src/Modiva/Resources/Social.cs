using System.Text.Json.Serialization;

namespace Modiva;

/// <summary>The social surface: posts, comments, direct messages and analytics.</summary>
public sealed class SocialResource
{
    /// <summary>Create, list, fetch and delete posts.</summary>
    public PostsResource Posts { get; }

    /// <summary>List and reply to comments.</summary>
    public CommentsResource Comments { get; }

    /// <summary>List and send direct messages.</summary>
    public MessagesResource Messages { get; }

    /// <summary>Account-level analytics.</summary>
    public AnalyticsResource Analytics { get; }

    internal SocialResource(HttpTransport http)
    {
        Posts = new PostsResource(http);
        Comments = new CommentsResource(http);
        Messages = new MessagesResource(http);
        Analytics = new AnalyticsResource(http);
    }
}

/// <summary>Create, list, fetch and delete social posts.</summary>
public sealed class PostsResource
{
    private readonly HttpTransport _http;
    internal PostsResource(HttpTransport http) => _http = http;

    /// <summary>Publish now, or schedule when <c>ScheduledAt</c> is set. Idempotent.</summary>
    public Task<Post> CreateAsync(CreatePostParams parameters, CancellationToken cancellationToken = default) =>
        _http.RequestAsync<Post>(HttpMethod.Post, "social/posts",
            new RequestOptions { Body = parameters, IdempotencyKey = RequestOptions.GenerateKey },
            cancellationToken);

    /// <summary>List posts (first page).</summary>
    public Task<IReadOnlyList<Post>> ListAsync(CancellationToken cancellationToken = default) =>
        _http.RequestAsync<IReadOnlyList<Post>>(HttpMethod.Get, "social/posts", cancellationToken: cancellationToken);

    /// <summary>Iterate every post across all pages.</summary>
    public IAsyncEnumerable<Post> ListAllAsync(CancellationToken cancellationToken = default) =>
        Paginator.PaginateAsync<Post>(_http, "social/posts", null, cancellationToken);

    /// <summary>Get a single post by id.</summary>
    public Task<Post> GetAsync(string id, CancellationToken cancellationToken = default) =>
        _http.RequestAsync<Post>(HttpMethod.Get, $"social/posts/{Uri.EscapeDataString(id)}", cancellationToken: cancellationToken);

    /// <summary>Delete a post.</summary>
    public Task<DeleteResult> DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        _http.RequestAsync<DeleteResult>(HttpMethod.Delete, $"social/posts/{Uri.EscapeDataString(id)}", cancellationToken: cancellationToken);
}

/// <summary>List and reply to comments on a connected integration.</summary>
public sealed class CommentsResource
{
    private readonly HttpTransport _http;
    internal CommentsResource(HttpTransport http) => _http = http;

    /// <summary>List comments for a target integration.</summary>
    public Task<ToolResult> ListAsync(TargetParams target, CancellationToken cancellationToken = default) =>
        _http.RequestAsync<ToolResult>(HttpMethod.Get, "social/comments",
            new RequestOptions { Query = TargetQuery.Of(target) }, cancellationToken);

    /// <summary>Reply to a comment.</summary>
    public Task<ToolResult> ReplyAsync(string commentId, string text, string? cid = null, CancellationToken cancellationToken = default)
    {
        var body = new ReplyBody { Text = text, Cid = cid };
        return _http.RequestAsync<ToolResult>(HttpMethod.Post,
            $"social/comments/{Uri.EscapeDataString(commentId)}/reply",
            new RequestOptions { Body = body }, cancellationToken);
    }

    private sealed class ReplyBody
    {
        [JsonPropertyName("text")] public string Text { get; init; } = "";
        [JsonPropertyName("cid")] public string? Cid { get; init; }
    }
}

/// <summary>List and send direct messages on a connected integration.</summary>
public sealed class MessagesResource
{
    private readonly HttpTransport _http;
    internal MessagesResource(HttpTransport http) => _http = http;

    /// <summary>List message threads for a target integration.</summary>
    public Task<ToolResult> ListAsync(TargetParams target, CancellationToken cancellationToken = default) =>
        _http.RequestAsync<ToolResult>(HttpMethod.Get, "social/messages",
            new RequestOptions { Query = TargetQuery.Of(target) }, cancellationToken);

    /// <summary>Send a direct message in a thread.</summary>
    public Task<ToolResult> SendAsync(string threadId, string text, TargetParams target, CancellationToken cancellationToken = default)
    {
        var body = new SendBody
        {
            ThreadId = threadId,
            Text = text,
            IntegrationSlug = target.IntegrationSlug,
            ConnectionId = target.ConnectionId,
        };
        return _http.RequestAsync<ToolResult>(HttpMethod.Post, "social/messages",
            new RequestOptions { Body = body }, cancellationToken);
    }

    private sealed class SendBody
    {
        [JsonPropertyName("threadId")] public string ThreadId { get; init; } = "";
        [JsonPropertyName("text")] public string Text { get; init; } = "";
        [JsonPropertyName("integrationSlug")] public string IntegrationSlug { get; init; } = "";
        [JsonPropertyName("connectionId")] public string? ConnectionId { get; init; }
    }
}

/// <summary>Account-level analytics for a connected integration.</summary>
public sealed class AnalyticsResource
{
    private readonly HttpTransport _http;
    internal AnalyticsResource(HttpTransport http) => _http = http;

    /// <summary>Fetch account analytics for a target integration.</summary>
    public Task<ToolResult> AccountAsync(TargetParams target, CancellationToken cancellationToken = default) =>
        _http.RequestAsync<ToolResult>(HttpMethod.Get, "social/analytics",
            new RequestOptions { Query = TargetQuery.Of(target) }, cancellationToken);
}

/// <summary>Builds the query map shared by target-scoped endpoints.</summary>
internal static class TargetQuery
{
    public static IReadOnlyDictionary<string, string?> Of(TargetParams target) => new Dictionary<string, string?>
    {
        ["integrationSlug"] = target.IntegrationSlug,
        ["connectionId"] = target.ConnectionId,
    };
}
