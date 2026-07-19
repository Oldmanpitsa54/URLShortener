using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Domain.Entities;

namespace UrlShortener.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Link> Links => Set<Link>();
    public DbSet<Click> Clicks => Set<Click>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Link>(entity =>
        {
            entity.HasIndex(link => link.Slug)
                .IsUnique();

            entity.Property(link => link.Slug)
                .HasMaxLength(16)
                .IsRequired();

            entity.Property(link => link.LongUrl)
                .HasMaxLength(2048)
                .IsRequired();

            entity.HasMany(link => link.Clicks)
                .WithOne(click => click.Link)
                .HasForeignKey(click => click.LinkId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Click>(entity =>
        {
            entity.HasIndex(click => click.LinkId);
        });
    }
}
