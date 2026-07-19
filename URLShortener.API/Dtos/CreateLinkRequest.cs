using System.ComponentModel.DataAnnotations;

namespace UrlShortener.Api.Dtos;

public class CreateLinkRequest
{
    [Required]
    [Url]
    [MaxLength(2048)]
    public required string LongUrl { get; set; }

    [MaxLength(16)]
    [RegularExpression("^[a-zA-Z0-9_-]+$",
        ErrorMessage = "Slug can only contain letters, digits, hyphens and underscores.")]
    public string? CustomSlug { get; set; }

    public DateTime? ExpiresAt { get; set; }
}
