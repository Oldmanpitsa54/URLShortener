namespace UrlShortener.Api.Domain;

public static class ReservedSlugs
{
    public static readonly IReadOnlySet<string> Values = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "api",
        "admin",
        "login",
        "logout",
        "signup",
        "health",
        "swagger",
        "favicon.ico",
        "robots.txt",
        "static",
        "assets",
    };

    public static bool IsReserved(string slug) => Values.Contains(slug);
}
