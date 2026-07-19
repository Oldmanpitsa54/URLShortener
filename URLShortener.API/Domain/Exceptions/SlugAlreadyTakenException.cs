namespace UrlShortener.Api.Domain.Exceptions;

public class SlugAlreadyTakenException : Exception
{
    public string Slug { get; }

    public SlugAlreadyTakenException(string slug)
        : base($"Slug '{slug}' is already taken.")
    {
        Slug = slug;
    }
}
