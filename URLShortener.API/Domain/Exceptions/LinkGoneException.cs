namespace UrlShortener.Api.Domain.Exceptions;

public class LinkGoneException : Exception
{
    public string Slug { get; }
    public LinkGoneReason Reason { get; }

    public LinkGoneException(string slug, LinkGoneReason reason)
        : base($"Link with slug '{slug}' is gone: {reason}.")
    {
        Slug = slug;
        Reason = reason;
    }
}
