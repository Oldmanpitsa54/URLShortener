using UrlShortener.Api.Data;
using UrlShortener.Api.Domain;
using UrlShortener.Api.Domain.Entities;

namespace UrlShortener.Api.Services;

public class ClickTrackingService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public ClickTrackingService(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task TrackAsync(int linkId, string? referrer, string? userAgent)
    {
        var click = new Click
        {
            LinkId = linkId,
            Timestamp = _clock.UtcNow,
            Referrer = referrer,
            UserAgent = userAgent,
        };

        _db.Clicks.Add(click);
        await _db.SaveChangesAsync();
    }
}
