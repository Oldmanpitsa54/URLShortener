using UrlShortener.Api.Domain.Entities;

namespace UrlShortener.Api.Dtos;

public record LinkResponse(string Slug, string ShortUrl, string LongUrl, DateTime CreatedAt, DateTime? ExpiresAt)
{
    public static LinkResponse FromEntity(Link link, string baseUrl) =>
        new(link.Slug, $"{baseUrl}/{link.Slug}", link.LongUrl, link.CreatedAt, link.ExpiresAt);
}
