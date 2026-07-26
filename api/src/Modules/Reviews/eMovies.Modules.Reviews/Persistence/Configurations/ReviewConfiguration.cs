using eMovies.Modules.Reviews.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace eMovies.Modules.Reviews.Persistence.Configurations;

public sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("reviews");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.MovieTitle).HasMaxLength(200).IsRequired();
        builder.Property(r => r.UserId).HasMaxLength(64).IsRequired();
        builder.Property(r => r.AuthorDisplayName).HasMaxLength(200);
        builder.Property(r => r.Headline).HasMaxLength(150);
        builder.Property(r => r.Body).HasMaxLength(4000);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.ModeratedBy).HasMaxLength(64);
        builder.Property(r => r.ModerationNote).HasMaxLength(500);
        builder.Property(r => r.CreatedBy).HasMaxLength(64);
        builder.Property(r => r.UpdatedBy).HasMaxLength(64);
        builder.Property(r => r.Version).IsRowVersion();

        // One review per user per movie, enforced by the database rather than by a
        // read-then-write check that two concurrent requests could both pass.
        builder.HasIndex(r => new { r.MovieId, r.UserId })
            .IsUnique()
            .HasDatabaseName("ix_reviews_movie_user");

        // Serves the "approved reviews for this movie" and average-rating queries.
        builder.HasIndex(r => new { r.MovieId, r.Status });

        builder.HasIndex(r => r.UserId);
        builder.HasIndex(r => r.Status);

        builder.ToTable(t => t.HasCheckConstraint(
            "ck_reviews_rating_range",
            @"""Rating"" >= 1 AND ""Rating"" <= 10"));
    }
}
