using eMovies.Modules.Catalog.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace eMovies.Modules.Catalog.Persistence.Configurations;

public sealed class MovieConfiguration : IEntityTypeConfiguration<Movie>
{
    public void Configure(EntityTypeBuilder<Movie> builder)
    {
        builder.ToTable("movies");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Title).HasMaxLength(200).IsRequired();
        builder.Property(m => m.Slug).HasMaxLength(220).IsRequired();
        builder.Property(m => m.Synopsis).HasMaxLength(4000);
        builder.Property(m => m.Language).HasMaxLength(60);
        builder.Property(m => m.PosterUrl).HasMaxLength(500);
        builder.Property(m => m.DailyRentalPrice).HasPrecision(10, 2);

        // Readable in psql and stable across enum renumbering.
        builder.Property(m => m.Rating).HasConversion<string>().HasMaxLength(20);

        builder.Property(m => m.CreatedBy).HasMaxLength(64);
        builder.Property(m => m.UpdatedBy).HasMaxLength(64);

        builder.HasIndex(m => m.Slug).IsUnique();
        builder.HasIndex(m => m.Title);
        builder.HasIndex(m => m.IsActive);

        // Postgres row version: no extra column, EF reads the xmin system column.
        builder.Property(m => m.Version).IsRowVersion();

        builder.HasMany(m => m.Genres)
            .WithMany(g => g.Movies)
            .UsingEntity(join => join.ToTable("movie_genres"));

        builder.ToTable(t => t.HasCheckConstraint(
            "ck_movies_copies",
            @"""CopiesAvailable"" >= 0 AND ""CopiesAvailable"" <= ""CopiesOwned"""));
    }
}
