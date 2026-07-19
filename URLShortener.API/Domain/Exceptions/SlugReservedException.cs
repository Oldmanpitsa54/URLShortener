namespace UrlShortener.Api.Domain.Exceptions;

public class SlugReservedException : Exception
{
    public string Slug { get; }

    public SlugReservedException(string slug)
        : base($"Slug '{slug}' is reserved and cannot be used.")
    {
        Slug = slug;
    }
}