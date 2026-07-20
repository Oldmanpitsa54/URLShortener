using UrlShortener.Api.Domain.Entities;
using UrlShortener.Tests.TestHelpers;

namespace UrlShortener.Tests.Domain;

public class LinkTests
{
    [Fact]
    public void IsExpired_ReturnsFalse_WhenExpiresAtIsNull()
    {
        var link = new Link { Slug = "abc123", LongUrl = "https://example.com", ExpiresAt = null };
        var clock = new FakeClock(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.False(link.IsExpired(clock));
    }

    [Fact]
    public void IsExpired_ReturnsTrue_WhenExpiresAtIsInThePast()
    {
        var link = new Link
        {
            Slug = "abc123",
            LongUrl = "https://example.com",
            ExpiresAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        };
        var clock = new FakeClock(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));

        Assert.True(link.IsExpired(clock));
    }

    [Fact]
    public void IsExpired_ReturnsFalse_WhenExpiresAtIsInTheFuture()
    {
        var link = new Link
        {
            Slug = "abc123",
            LongUrl = "https://example.com",
            ExpiresAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
        };
        var clock = new FakeClock(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.False(link.IsExpired(clock));
    }

    [Fact]
    public void IsExpired_ReturnsTrue_WhenExpiresAtExactlyEqualsCurrentTime()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var link = new Link { Slug = "abc123", LongUrl = "https://example.com", ExpiresAt = now };
        var clock = new FakeClock(now);

        Assert.True(link.IsExpired(clock));
    }

    [Fact]
    public void Deactivate_SetsIsActiveToFalse()
    {
        var link = new Link { Slug = "abc123", LongUrl = "https://example.com" };
        Assert.True(link.IsActive);

        link.Deactivate();

        Assert.False(link.IsActive);
    }
}
