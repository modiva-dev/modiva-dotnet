namespace Modiva;

/// <summary>
/// Base class for every error surfaced by the Modiva SDK. Subclasses map onto
/// the documented error taxonomy; catch <see cref="ModivaException"/> to handle
/// them all uniformly.
/// </summary>
public class ModivaException : Exception
{
    /// <summary>HTTP status code, when the failure came from a response.</summary>
    public int? Status { get; }

    /// <summary>Machine-readable error code from the response envelope.</summary>
    public string? Code { get; }

    /// <summary>Free-form structured details from the response envelope.</summary>
    public object? Details { get; }

    /// <summary>Value of the <c>x-request-id</c> response header, when present.</summary>
    public string? RequestId { get; }

    /// <summary>Initializes a new <see cref="ModivaException"/>.</summary>
    public ModivaException(
        string message,
        int? status = null,
        string? code = null,
        object? details = null,
        string? requestId = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Status = status;
        Code = code;
        Details = details;
        RequestId = requestId;
    }
}

/// <summary>The request was rejected as invalid (HTTP 400).</summary>
public sealed class BadRequestException : ModivaException
{
    /// <inheritdoc cref="BadRequestException"/>
    public BadRequestException(string message, int? status = null, string? code = null, object? details = null, string? requestId = null)
        : base(message, status, code, details, requestId) { }
}

/// <summary>The API key is missing or invalid (HTTP 401).</summary>
public sealed class AuthenticationException : ModivaException
{
    /// <inheritdoc cref="AuthenticationException"/>
    public AuthenticationException(string message, int? status = null, string? code = null, object? details = null, string? requestId = null)
        : base(message, status, code, details, requestId) { }
}

/// <summary>The key is valid but lacks permission for this action (HTTP 403).</summary>
public sealed class PermissionException : ModivaException
{
    /// <inheritdoc cref="PermissionException"/>
    public PermissionException(string message, int? status = null, string? code = null, object? details = null, string? requestId = null)
        : base(message, status, code, details, requestId) { }
}

/// <summary>The requested resource does not exist (HTTP 404).</summary>
public sealed class NotFoundException : ModivaException
{
    /// <inheritdoc cref="NotFoundException"/>
    public NotFoundException(string message, int? status = null, string? code = null, object? details = null, string? requestId = null)
        : base(message, status, code, details, requestId) { }
}

/// <summary>The request conflicts with the current state (HTTP 409).</summary>
public sealed class ConflictException : ModivaException
{
    /// <inheritdoc cref="ConflictException"/>
    public ConflictException(string message, int? status = null, string? code = null, object? details = null, string? requestId = null)
        : base(message, status, code, details, requestId) { }
}

/// <summary>The client has been rate limited (HTTP 429).</summary>
public sealed class RateLimitException : ModivaException
{
    /// <summary>How long to wait before retrying, parsed from <c>Retry-After</c>.</summary>
    public TimeSpan? RetryAfter { get; }

    /// <inheritdoc cref="RateLimitException"/>
    public RateLimitException(string message, int? status = null, string? code = null, object? details = null, string? requestId = null, TimeSpan? retryAfter = null)
        : base(message, status, code, details, requestId)
    {
        RetryAfter = retryAfter;
    }
}

/// <summary>The API failed to process the request (HTTP 5xx).</summary>
public sealed class ServerException : ModivaException
{
    /// <inheritdoc cref="ServerException"/>
    public ServerException(string message, int? status = null, string? code = null, object? details = null, string? requestId = null)
        : base(message, status, code, details, requestId) { }
}

/// <summary>A transport-level failure (timeout, DNS, connection reset).</summary>
public sealed class ConnectionException : ModivaException
{
    /// <inheritdoc cref="ConnectionException"/>
    public ConnectionException(string message, Exception? innerException = null)
        : base(message, innerException: innerException) { }
}
