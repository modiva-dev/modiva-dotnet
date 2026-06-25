using System.Text.Json;

namespace Modiva;

/// <summary>Maps an HTTP status + <c>{ error }</c> envelope to a typed exception.</summary>
internal static class ErrorMapper
{
    public static ModivaException FromResponse(int status, string? rawBody, string? requestId, TimeSpan? retryAfter)
    {
        string? code = null;
        string? message = null;
        object? details = null;

        if (!string.IsNullOrWhiteSpace(rawBody))
        {
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("error", out var error)
                    && error.ValueKind == JsonValueKind.Object)
                {
                    if (error.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String)
                        code = c.GetString();
                    if (error.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                        message = m.GetString();
                    if (error.TryGetProperty("details", out var d))
                        details = d.Clone();
                }
            }
            catch (JsonException)
            {
                // Non-JSON error body — fall back to a generic message.
            }
        }

        message ??= $"HTTP {status}";

        return status switch
        {
            400 => new BadRequestException(message, status, code, details, requestId),
            401 => new AuthenticationException(message, status, code, details, requestId),
            403 => new PermissionException(message, status, code, details, requestId),
            404 => new NotFoundException(message, status, code, details, requestId),
            409 => new ConflictException(message, status, code, details, requestId),
            429 => new RateLimitException(message, status, code, details, requestId, retryAfter),
            >= 500 => new ServerException(message, status, code, details, requestId),
            _ => new ModivaException(message, status, code, details, requestId),
        };
    }
}
