namespace UrlShortener.Api.Domain;

public interface IClock
{
    DateTime UtcNow { get; }
}
