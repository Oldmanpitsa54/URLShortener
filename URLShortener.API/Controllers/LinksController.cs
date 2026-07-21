using Microsoft.AspNetCore.Mvc;
using UrlShortener.Api.Dtos;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Controllers;

[ApiController]
[Route("api/links")]
public class LinksController : ControllerBase
{
    private readonly LinkService _linkService;
    private readonly StatsService _statsService;

    public LinksController(LinkService linkService, StatsService statsService)
    {
        _linkService = linkService;
        _statsService = statsService;
    }

    [HttpPost]
    public async Task<ActionResult<LinkResponse>> Create(CreateLinkRequest request)
    {
        var link = await _linkService.CreateAsync(request);
        var response = LinkResponse.FromEntity(link, GetBaseUrl());

        return CreatedAtAction(nameof(GetBySlug), new { slug = link.Slug }, response);
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<LinkResponse>> GetBySlug(string slug)
    {
        var link = await _linkService.GetAsync(slug);
        return Ok(LinkResponse.FromEntity(link, GetBaseUrl()));
    }

    [HttpGet("{slug}/stats")]
    public async Task<ActionResult<StatsResponse>> GetStats(string slug)
    {
        var link = await _linkService.GetAsync(slug);
        var stats = await _statsService.GetStatsAsync(link.Id);
        return Ok(StatsResponse.FromLinkStats(stats));
    }

    [HttpDelete("{slug}")]
    public async Task<IActionResult> Deactivate(string slug)
    {
        await _linkService.DeactivateAsync(slug);
        return NoContent();
    }

    private string GetBaseUrl() => $"{Request.Scheme}://{Request.Host}";
}
