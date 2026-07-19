using UrlShortener.Api.Domain.Entities;

namespace UrlShortener.Api.Dtos;

public record LinkResponse(string Slug, string LongUrl, DateTime CreatedAt, DateTime? ExpiresAt)
{
    public static LinkResponse FromEntity(Link link) =>
        new(link.Slug, link.LongUrl, link.CreatedAt, link.ExpiresAt);
}
