using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Domain;
using UrlShortener.Api.Domain.Entities;
using UrlShortener.Api.Domain.Exceptions;
using UrlShortener.Api.Dtos;

namespace UrlShortener.Api.Services;

public class LinkService
{
    private const int MaxSlugGenerationAttempts = 5;

    private readonly AppDbContext _db;
    private readonly IRandomSlugGenerator _slugGenerator;
    private readonly IClock _clock;

    public LinkService(AppDbContext db, IRandomSlugGenerator slugGenerator, IClock clock)
    {
        _db = db;
        _slugGenerator = slugGenerator;
        _clock = clock;
    }

    public async Task<Link> CreateAsync(CreateLinkRequest request)
    {
        var isCustomSlug = !string.IsNullOrWhiteSpace(request.CustomSlug);

        if (isCustomSlug && ReservedSlugs.IsReserved(request.CustomSlug!))
        {
            throw new SlugReservedException(request.CustomSlug!);
        }

        for (var attempt = 1; attempt <= MaxSlugGenerationAttempts; attempt++)
        {
            var slug = isCustomSlug ? request.CustomSlug! : _slugGenerator.Generate();

            var link = new Link
            {
                Slug = slug,
                LongUrl = request.LongUrl,
                CreatedAt = _clock.UtcNow,
                ExpiresAt = request.ExpiresAt,
            };

            _db.Links.Add(link);

            try
            {
                await _db.SaveChangesAsync();
                return link;
            }
            catch (DbUpdateException ex) when (IsUniqueSlugViolation(ex))
            {
                _db.Entry(link).State = EntityState.Detached;

                if (isCustomSlug)
                {
                    throw new SlugAlreadyTakenException(slug);
                }
            }
        }

        throw new InvalidOperationException(
            $"Could not generate a unique slug after {MaxSlugGenerationAttempts} attempts.");
    }

    public async Task<Link> GetAsync(string slug)
    {
        var link = await _db.Links.FirstOrDefaultAsync(l => l.Slug == slug)
            ?? throw new LinkNotFoundException(slug);

        if (!link.IsActive)
        {
            throw new LinkGoneException(slug, LinkGoneReason.Deactivated);
        }

        if (link.IsExpired(_clock))
        {
            throw new LinkGoneException(slug, LinkGoneReason.Expired);
        }

        return link;
    }

    public async Task DeactivateAsync(string slug)
    {
        var link = await _db.Links.FirstOrDefaultAsync(l => l.Slug == slug)
            ?? throw new LinkNotFoundException(slug);

        link.Deactivate();
        await _db.SaveChangesAsync();
    }

    private static bool IsUniqueSlugViolation(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 };
}
