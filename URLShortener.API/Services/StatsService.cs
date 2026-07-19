using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;

namespace UrlShortener.Api.Services;

public record LinkStats(
    int TotalClicks,
    IReadOnlyList<DailyClickCount> ClicksPerDay,
    IReadOnlyList<ReferrerCount> TopReferrers,
    IReadOnlyList<UserAgentCount> TopUserAgents);

public record DailyClickCount(DateOnly Date, int Count);
public record ReferrerCount(string Referrer, int Count);
public record UserAgentCount(string UserAgent, int Count);

public class StatsService
{
    private const int TopN = 5;

    private const string UnknownReferrer = "(direct)";
    private const string UnknownUserAgent = "(unknown)";

    private readonly AppDbContext _db;

    public StatsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<LinkStats> GetStatsAsync(int linkId)
    {
        var clicksQuery = _db.Clicks.Where(c => c.LinkId == linkId);

        var totalClicks = await clicksQuery.CountAsync();

        var rawClicksPerDay = await clicksQuery
            .GroupBy(c => c.Timestamp.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(x => x.Date)
            .ToListAsync();

        var clicksPerDay = rawClicksPerDay
            .Select(x => new DailyClickCount(DateOnly.FromDateTime(x.Date), x.Count))
            .ToList();

        var topReferrers = await clicksQuery
            .GroupBy(c => c.Referrer ?? UnknownReferrer)
            .Select(g => new ReferrerCount(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .Take(TopN)
            .ToListAsync();

        var topUserAgents = await clicksQuery
            .GroupBy(c => c.UserAgent ?? UnknownUserAgent)
            .Select(g => new UserAgentCount(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .Take(TopN)
            .ToListAsync();

        return new LinkStats(totalClicks, clicksPerDay, topReferrers, topUserAgents);
    }
}
