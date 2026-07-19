namespace UrlShortener.Api.Dtos;

public record ErrorResponse(string Message, string? Reason = null);
