using eMovies.Modules.Catalog.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace eMovies.Modules.Catalog.Persistence.Configurations;

public sealed class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        builder.ToTable("genres");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Name).HasMaxLength(80).IsRequired();
        builder.Property(g => g.Slug).HasMaxLength(80).IsRequired();
        builder.Property(g => g.Description).HasMaxLength(500);
        builder.Property(g => g.CreatedBy).HasMaxLength(64);
        builder.Property(g => g.UpdatedBy).HasMaxLength(64);

        builder.HasIndex(g => g.Slug).IsUnique();

        SeedStarterGenres(builder);
    }

    /// <summary>
    /// A baseline set of genres so a fresh database is usable straight after migrating.
    /// Ids and timestamps are hard-coded because seed data must be deterministic —
    /// otherwise every scaffolded migration would show spurious changes.
    /// </summary>
    private static void SeedStarterGenres(EntityTypeBuilder<Genre> builder)
    {
        var seededAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        (string Id, string Name, string Slug, string Description)[] genres =
        [
            ("0194f6b0-0001-7000-8000-000000000001", "Action", "action", "High-stakes stunts, chases and fights."),
            ("0194f6b0-0001-7000-8000-000000000002", "Comedy", "comedy", "Films made to make you laugh."),
            ("0194f6b0-0001-7000-8000-000000000003", "Drama", "drama", "Character-driven stories with serious themes."),
            ("0194f6b0-0001-7000-8000-000000000004", "Science Fiction", "science-fiction", "Speculative futures, space and technology."),
            ("0194f6b0-0001-7000-8000-000000000005", "Thriller", "thriller", "Suspense-driven stories that keep the tension high."),
            ("0194f6b0-0001-7000-8000-000000000006", "Horror", "horror", "Films designed to unsettle and frighten."),
            ("0194f6b0-0001-7000-8000-000000000007", "Documentary", "documentary", "Non-fiction storytelling about real events."),
            ("0194f6b0-0001-7000-8000-000000000008", "Animation", "animation", "Animated features for every age."),
        ];

        builder.HasData(genres.Select(g => new Genre
        {
            Id = Guid.Parse(g.Id),
            Name = g.Name,
            Slug = g.Slug,
            Description = g.Description,
            CreatedAtUtc = seededAt,
            CreatedBy = "seed",
        }));
    }
}
