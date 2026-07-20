using UrlShortener.Api.Domain.Entities;
using UrlShortener.Api.Services;
using UrlShortener.Tests.TestHelpers;

namespace UrlShortener.Tests.Services;

public class StatsServiceTests : IDisposable
{
    private readonly SqliteInMemoryDbContextFactory _dbFactory = new();
    private readonly StatsService _service;

    public StatsServiceTests()
    {
        _service = new StatsService(_dbFactory.Context);
    }

    public void Dispose() => _dbFactory.Dispose();

    private async Task<Link> CreateLinkWithClicksAsync(params Click[] clicks)
    {
        var link = new Link
        {
            Slug = Guid.NewGuid().ToString("N")[..6],
            LongUrl = "https://example.com",
            CreatedAt = DateTime.UtcNow,
        };
        _dbFactory.Context.Links.Add(link);
        await _dbFactory.Context.SaveChangesAsync();

        foreach (var click in clicks)
        {
            click.LinkId = link.Id;
            _dbFactory.Context.Clicks.Add(click);
        }
        await _dbFactory.Context.SaveChangesAsync();

        return link;
    }

    [Fact]
    public async Task GetStatsAsync_ReturnsZeroTotalClicks_WhenLinkHasNoClicks()
    {
        var link = await CreateLinkWithClicksAsync();

        var stats = await _service.GetStatsAsync(link.Id);

        Assert.Equal(0, stats.TotalClicks);
        Assert.Empty(stats.ClicksPerDay);
        Assert.Empty(stats.TopReferrers);
        Assert.Empty(stats.TopUserAgents);
    }

    [Fact]
    public async Task GetStatsAsync_CountsTotalClicksCorrectly()
    {
        var link = await CreateLinkWithClicksAsync(
            new Click { Timestamp = DateTime.UtcNow },
            new Click { Timestamp = DateTime.UtcNow },
            new Click { Timestamp = DateTime.UtcNow });

        var stats = await _service.GetStatsAsync(link.Id);

        Assert.Equal(3, stats.TotalClicks);
    }

    [Fact]
    public async Task GetStatsAsync_GroupsClicksByCalendarDay()
    {
        var day1 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var day2 = new DateTime(2026, 1, 2, 5, 0, 0, DateTimeKind.Utc);

        var link = await CreateLinkWithClicksAsync(
            new Click { Timestamp = day1 },
            new Click { Timestamp = day1.AddHours(5) },
            new Click { Timestamp = day2 });

        var stats = await _service.GetStatsAsync(link.Id);

        Assert.Equal(2, stats.ClicksPerDay.Count);
        Assert.Contains(stats.ClicksPerDay, x => x.Date == DateOnly.FromDateTime(day1) && x.Count == 2);
        Assert.Contains(stats.ClicksPerDay, x => x.Date == DateOnly.FromDateTime(day2) && x.Count == 1);
    }

    [Fact]
    public async Task GetStatsAsync_GroupsClicksWithoutReferrer_AsDirect()
    {
        var link = await CreateLinkWithClicksAsync(
            new Click { Timestamp = DateTime.UtcNow, Referrer = null },
            new Click { Timestamp = DateTime.UtcNow, Referrer = null });

        var stats = await _service.GetStatsAsync(link.Id);

        var directGroup = Assert.Single(stats.TopReferrers);
        Assert.Equal("(direct)", directGroup.Referrer);
        Assert.Equal(2, directGroup.Count);
    }

    [Fact]
    public async Task GetStatsAsync_GroupsClicksWithoutUserAgent_AsUnknown()
    {
        var link = await CreateLinkWithClicksAsync(
            new Click { Timestamp = DateTime.UtcNow, UserAgent = null });

        var stats = await _service.GetStatsAsync(link.Id);

        var unknownGroup = Assert.Single(stats.TopUserAgents);
        Assert.Equal("(unknown)", unknownGroup.UserAgent);
    }

    [Fact]
    public async Task GetStatsAsync_OrdersTopReferrersByCountDescending()
    {
        var link = await CreateLinkWithClicksAsync(
            new Click { Timestamp = DateTime.UtcNow, Referrer = "a.com" },
            new Click { Timestamp = DateTime.UtcNow, Referrer = "b.com" },
            new Click { Timestamp = DateTime.UtcNow, Referrer = "b.com" },
            new Click { Timestamp = DateTime.UtcNow, Referrer = "b.com" });

        var stats = await _service.GetStatsAsync(link.Id);

        Assert.Equal("b.com", stats.TopReferrers[0].Referrer);
        Assert.Equal(3, stats.TopReferrers[0].Count);
        Assert.Equal("a.com", stats.TopReferrers[1].Referrer);
        Assert.Equal(1, stats.TopReferrers[1].Count);
    }

    [Fact]
    public async Task GetStatsAsync_DoesNotIncludeClicksFromOtherLinks()
    {
        var link1 = await CreateLinkWithClicksAsync(new Click { Timestamp = DateTime.UtcNow });
        await CreateLinkWithClicksAsync(
            new Click { Timestamp = DateTime.UtcNow },
            new Click { Timestamp = DateTime.UtcNow });

        var stats = await _service.GetStatsAsync(link1.Id);

        Assert.Equal(1, stats.TotalClicks);
    }
}
