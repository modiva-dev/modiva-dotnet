using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Modiva;

/// <summary>
/// Stateless helpers to verify inbound Modiva webhook deliveries. The
/// <c>Modiva-Signature</c> header is <c>t=&lt;unixSeconds&gt;,v1=&lt;hex&gt;</c>,
/// where the signed string is <c>"{t}.{rawBody}"</c> HMAC-SHA256'd with the
/// endpoint secret.
/// </summary>
public static class Webhooks
{
    private static readonly TimeSpan DefaultTolerance = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Verify a webhook delivery. Pass the RAW request body exactly as received
    /// (do not re-serialize). Returns <c>false</c> on any mismatch or when the
    /// timestamp is older than <paramref name="tolerance"/> (default 5 minutes).
    /// </summary>
    public static bool Verify(string rawBody, string? signatureHeader, string secret, TimeSpan? tolerance = null)
    {
        if (string.IsNullOrEmpty(signatureHeader)) return false;
        if (!TryParseSignature(signatureHeader, out var timestamp, out var v1Hex)) return false;

        var window = tolerance ?? DefaultTolerance;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (Math.Abs(now - timestamp) > (long)window.TotalSeconds) return false;

        var signed = $"{timestamp}.{rawBody}";
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(signed));

        byte[] provided;
        try
        {
            provided = Convert.FromHexString(v1Hex);
        }
        catch (FormatException)
        {
            return false;
        }

        if (provided.Length != expected.Length) return false;
        return CryptographicOperations.FixedTimeEquals(provided, expected);
    }

    /// <summary>
    /// Verify a delivery and parse it into a typed <see cref="WebhookEvent"/>,
    /// throwing <see cref="ModivaException"/> on an invalid signature — the
    /// convenient one-call path for webhook handlers.
    /// </summary>
    public static WebhookEvent ConstructEvent(string rawBody, string? signatureHeader, string secret, TimeSpan? tolerance = null)
    {
        if (!Verify(rawBody, signatureHeader, secret, tolerance))
            throw new ModivaException("Invalid Modiva webhook signature.");

        var ev = JsonSerializer.Deserialize<WebhookEvent>(rawBody, ModivaJson.Options);
        if (ev is null)
            throw new ModivaException("Webhook body could not be parsed.");
        return ev;
    }

    private static bool TryParseSignature(string header, out long timestamp, out string v1Hex)
    {
        timestamp = 0;
        v1Hex = "";
        long? t = null;
        string? v1 = null;

        foreach (var part in header.Split(','))
        {
            var idx = part.IndexOf('=');
            if (idx <= 0) continue;
            var key = part[..idx].Trim();
            var value = part[(idx + 1)..].Trim();
            switch (key)
            {
                case "t" when long.TryParse(value, out var parsed):
                    t = parsed;
                    break;
                case "v1":
                    v1 = value;
                    break;
            }
        }

        if (t is null || string.IsNullOrEmpty(v1)) return false;
        timestamp = t.Value;
        v1Hex = v1;
        return true;
    }
}
