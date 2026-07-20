using UrlShortener.Api.Domain.Exceptions;
using UrlShortener.Api.Dtos;
using UrlShortener.Api.Services;
using UrlShortener.Tests.TestHelpers;

namespace UrlShortener.Tests.Services;

public class LinkServiceTests : IDisposable
{
    private readonly SqliteInMemoryDbContextFactory _dbFactory = new();
    private readonly FakeClock _clock = new(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

    public void Dispose() => _dbFactory.Dispose();

    private LinkService CreateService(IRandomSlugGenerator? slugGenerator = null) =>
        new(_dbFactory.Context, slugGenerator ?? new RandomSlugGenerator(), _clock);

    [Fact]
    public async Task CreateAsync_GeneratesRandomSlug_WhenNoCustomSlugProvided()
    {
        var service = CreateService(new QueueSlugGenerator("abc123"));

        var link = await service.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com" });

        Assert.Equal("abc123", link.Slug);
        Assert.Equal(_clock.UtcNow, link.CreatedAt);
    }

    [Fact]
    public async Task CreateAsync_UsesCustomSlug_WhenProvided()
    {
        var service = CreateService();

        var link = await service.CreateAsync(new CreateLinkRequest
        {
            LongUrl = "https://example.com",
            CustomSlug = "my-link",
        });

        Assert.Equal("my-link", link.Slug);
    }

    [Fact]
    public async Task CreateAsync_Throws_SlugReservedException_WhenCustomSlugIsReserved()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<SlugReservedException>(() =>
            service.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com", CustomSlug = "admin" }));
    }

    [Fact]
    public async Task CreateAsync_Throws_SlugAlreadyTakenException_WhenCustomSlugAlreadyExists()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com/one", CustomSlug = "taken" });

        await Assert.ThrowsAsync<SlugAlreadyTakenException>(() =>
            service.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com/two", CustomSlug = "taken" }));
    }

    [Fact]
    public async Task CreateAsync_RetriesWithNewSlug_WhenRandomlyGeneratedSlugCollides()
    {
        var setupService = CreateService();
        await setupService.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com/first", CustomSlug = "aaaaaa" });

        var service = CreateService(new QueueSlugGenerator("aaaaaa", "bbbbbb"));

        var link = await service.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com/second" });

        Assert.Equal("bbbbbb", link.Slug);
    }

    [Fact]
    public async Task GetAsync_Throws_LinkNotFoundException_WhenSlugDoesNotExist()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<LinkNotFoundException>(() => service.GetAsync("does-not-exist"));
    }

    [Fact]
    public async Task GetAsync_Throws_LinkGoneException_WithDeactivatedReason_WhenLinkIsDeactivated()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com", CustomSlug = "deact" });
        await service.DeactivateAsync("deact");

        var ex = await Assert.ThrowsAsync<LinkGoneException>(() => service.GetAsync("deact"));

        Assert.Equal(LinkGoneReason.Deactivated, ex.Reason);
    }

    [Fact]
    public async Task GetAsync_Throws_LinkGoneException_WithExpiredReason_WhenLinkIsExpired()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateLinkRequest
        {
            LongUrl = "https://example.com",
            CustomSlug = "expd",
            ExpiresAt = _clock.UtcNow.AddSeconds(-1),
        });

        var ex = await Assert.ThrowsAsync<LinkGoneException>(() => service.GetAsync("expd"));

        Assert.Equal(LinkGoneReason.Expired, ex.Reason);
    }

    [Fact]
    public async Task GetAsync_PrefersDeactivatedReason_WhenLinkIsBothDeactivatedAndExpired()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateLinkRequest
        {
            LongUrl = "https://example.com",
            CustomSlug = "both",
            ExpiresAt = _clock.UtcNow.AddSeconds(-1),
        });
        await service.DeactivateAsync("both");

        var ex = await Assert.ThrowsAsync<LinkGoneException>(() => service.GetAsync("both"));

        Assert.Equal(LinkGoneReason.Deactivated, ex.Reason);
    }

    [Fact]
    public async Task DeactivateAsync_SetsLinkInactive()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com", CustomSlug = "todeact" });

        await service.DeactivateAsync("todeact");

        var ex = await Assert.ThrowsAsync<LinkGoneException>(() => service.GetAsync("todeact"));
        Assert.Equal(LinkGoneReason.Deactivated, ex.Reason);
    }

    [Fact]
    public async Task DeactivateAsync_IsIdempotent_WhenCalledTwice()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateLinkRequest { LongUrl = "https://example.com", CustomSlug = "twice" });

        await service.DeactivateAsync("twice");

        var exception = await Record.ExceptionAsync(() => service.DeactivateAsync("twice"));
        Assert.Null(exception);
    }

    [Fact]
    public async Task DeactivateAsync_Throws_LinkNotFoundException_WhenSlugDoesNotExist()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<LinkNotFoundException>(() => service.DeactivateAsync("does-not-exist"));
    }
}
