namespace UrlShortener.Api.Domain.Exceptions;

public class LinkNotFoundException : Exception
{
    public string Slug { get; }

    public LinkNotFoundException(string slug)
        : base($"Link with slug '{slug}' was not found.")
    {
        Slug = slug;
    }
}
