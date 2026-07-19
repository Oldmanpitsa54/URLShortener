namespace UrlShortener.Api.Domain.Entities;

public class Link
{
    public int Id { get; set; }
    public required string Slug { get; set; }
    public required string LongUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Click> Clicks { get; set; } = new List<Click>();

    public bool IsExpired(IClock clock) =>
        ExpiresAt.HasValue && ExpiresAt.Value <= clock.UtcNow;

    public void Deactivate() => IsActive = false;
}
