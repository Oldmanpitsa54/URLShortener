using UrlShortener.Api.Services;

namespace UrlShortener.Api.Dtos;

public record StatsResponse(
    int TotalClicks,
    IReadOnlyList<ClicksPerDayEntry> ClicksPerDay,
    IReadOnlyList<ReferrerEntry> TopReferrers,
    IReadOnlyList<UserAgentEntry> TopUserAgents)
{
    public static StatsResponse FromLinkStats(LinkStats stats) => new(
        stats.TotalClicks,
        stats.ClicksPerDay.Select(x => new ClicksPerDayEntry(x.Date, x.Count)).ToList(),
        stats.TopReferrers.Select(x => new ReferrerEntry(x.Referrer, x.Count)).ToList(),
        stats.TopUserAgents.Select(x => new UserAgentEntry(x.UserAgent, x.Count)).ToList());
}

public record ClicksPerDayEntry(DateOnly Date, int Count);
public record ReferrerEntry(string Referrer, int Count);
public record UserAgentEntry(string UserAgent, int Count);
