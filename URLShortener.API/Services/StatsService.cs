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

        var timestamps = await clicksQuery
            .Select(c => c.Timestamp)
            .ToListAsync();

        var clicksPerDay = timestamps
            .GroupBy(t => DateOnly.FromDateTime(t))
            .Select(g => new DailyClickCount(g.Key, g.Count()))
            .OrderBy(x => x.Date)
            .ToList();

        var rawTopReferrers = await clicksQuery
            .GroupBy(c => c.Referrer ?? UnknownReferrer)
            .Select(g => new { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(TopN)
            .ToListAsync();

        var topReferrers = rawTopReferrers
            .Select(x => new ReferrerCount(x.Key, x.Count))
            .ToList();

        var rawTopUserAgents = await clicksQuery
            .GroupBy(c => c.UserAgent ?? UnknownUserAgent)
            .Select(g => new { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(TopN)
            .ToListAsync();

        var topUserAgents = rawTopUserAgents
            .Select(x => new UserAgentCount(x.Key, x.Count))
            .ToList();

        return new LinkStats(totalClicks, clicksPerDay, topReferrers, topUserAgents);
    }
}
