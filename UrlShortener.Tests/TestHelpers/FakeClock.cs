using UrlShortener.Api.Domain;

namespace UrlShortener.Tests.TestHelpers;

public class FakeClock : IClock
{
    public DateTime UtcNow { get; set; }

    public FakeClock(DateTime utcNow)
    {
        UtcNow = utcNow;
    }
}
