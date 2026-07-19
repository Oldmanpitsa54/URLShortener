namespace UrlShortener.Api.Domain.Entities;

public class Click
{
    public int Id { get; set; }
    public int LinkId { get; set; }
    public Link Link { get; set; } = null!;

    public DateTime Timestamp { get; set; }
    public string? Referrer { get; set; }
    public string? UserAgent { get; set; }
}
