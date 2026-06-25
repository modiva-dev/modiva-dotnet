using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Modiva.Tests;

public class WebhookTests
{
    private const string Secret = "whsec_test";

    private static string Sign(string body, long timestamp, string secret)
    {
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{body}"));
        return Convert.ToHexString(mac).ToLowerInvariant();
    }

    private static string Header(string body, long timestamp, string secret) =>
        $"t={timestamp},v1={Sign(body, timestamp, secret)}";

    [Fact]
    public void VerifyAcceptsValidSignature()
    {
        var body = """{"id":"evt_1","type":"post.published","createdAt":"2026-01-01T00:00:00Z","data":{}}""";
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        Assert.True(Webhooks.Verify(body, Header(body, ts, Secret), Secret));
    }

    [Fact]
    public void VerifyRejectsTamperedBody()
    {
        var body = """{"id":"evt_1","type":"post.published","createdAt":"2026-01-01T00:00:00Z","data":{}}""";
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var header = Header(body, ts, Secret);

        var tampered = body.Replace("post.published", "post.failed");
        Assert.False(Webhooks.Verify(tampered, header, Secret));
    }

    [Fact]
    public void VerifyRejectsWrongSecret()
    {
        var body = """{"id":"evt_1"}""";
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        Assert.False(Webhooks.Verify(body, Header(body, ts, Secret), "whsec_other"));
    }

    [Fact]
    public void VerifyRejectsOldTimestamp()
    {
        var body = """{"id":"evt_1"}""";
        var oldTs = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeSeconds();

        Assert.False(Webhooks.Verify(body, Header(body, oldTs, Secret), Secret));
    }

    [Fact]
    public void VerifyHonorsCustomTolerance()
    {
        var body = """{"id":"evt_1"}""";
        var ts = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeSeconds();

        Assert.True(Webhooks.Verify(body, Header(body, ts, Secret), Secret, TimeSpan.FromMinutes(15)));
    }

    [Fact]
    public void VerifyRejectsMissingOrMalformedHeader()
    {
        var body = """{"id":"evt_1"}""";
        Assert.False(Webhooks.Verify(body, null, Secret));
        Assert.False(Webhooks.Verify(body, "", Secret));
        Assert.False(Webhooks.Verify(body, "garbage", Secret));
        Assert.False(Webhooks.Verify(body, "v1=abc", Secret));
    }

    [Fact]
    public void ConstructEventParsesValidDelivery()
    {
        var body = """{"id":"evt_1","type":"post.published","createdAt":"2026-01-01T00:00:00Z","data":{"postId":"p_1"}}""";
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var ev = Webhooks.ConstructEvent(body, Header(body, ts, Secret), Secret);

        Assert.Equal("evt_1", ev.Id);
        Assert.Equal("post.published", ev.Type);
        Assert.Equal("p_1", ev.Data.GetProperty("postId").GetString());
    }

    [Fact]
    public void ConstructEventThrowsOnInvalidSignature()
    {
        var body = """{"id":"evt_1"}""";
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var header = Header(body, ts, Secret);

        Assert.Throws<ModivaException>(() => Webhooks.ConstructEvent(body + "x", header, Secret));
    }
}
