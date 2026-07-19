using Microsoft.AspNetCore.Mvc;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Controllers;

[ApiController]
[Route("/")]
public class RedirectController : ControllerBase
{
    private readonly LinkService _linkService;
    private readonly ClickTrackingService _clickTrackingService;

    public RedirectController(LinkService linkService, ClickTrackingService clickTrackingService)
    {
        _linkService = linkService;
        _clickTrackingService = clickTrackingService;
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> RedirectToLongUrl(string slug)
    {
        var link = await _linkService.GetAsync(slug);

        await _clickTrackingService.TrackAsync(
            link.Id,
            HeaderOrNull(Request.Headers, "Referer"),
            HeaderOrNull(Request.Headers, "User-Agent"));

        return Redirect(link.LongUrl);
    }

    private static string? HeaderOrNull(IHeaderDictionary headers, string name) =>
        headers.TryGetValue(name, out var values) && !string.IsNullOrEmpty(values.ToString())
            ? values.ToString()
            : null;
}
