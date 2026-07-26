using eMovies.Modules.Rentals.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace eMovies.Modules.Rentals.Persistence.Configurations;

public sealed class RentalConfiguration : IEntityTypeConfiguration<Rental>
{
    public void Configure(EntityTypeBuilder<Rental> builder)
    {
        builder.ToTable("rentals");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.MovieTitle).HasMaxLength(200).IsRequired();
        builder.Property(r => r.UserId).HasMaxLength(64).IsRequired();
        builder.Property(r => r.DailyPrice).HasPrecision(10, 2);
        builder.Property(r => r.TotalCharged).HasPrecision(10, 2);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.CreatedBy).HasMaxLength(64);
        builder.Property(r => r.UpdatedBy).HasMaxLength(64);
        builder.Property(r => r.Version).IsRowVersion();

        // "My rentals", newest first — the most common query in this module.
        builder.HasIndex(r => new { r.UserId, r.RentedAtUtc })
            .IsDescending(false, true);

        builder.HasIndex(r => r.MovieId);
        builder.HasIndex(r => r.Status);

        // No foreign key to catalog.movies on purpose: cross-module references are
        // logical, which keeps each module's schema independently deployable.
    }
}
