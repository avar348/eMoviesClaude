using eMovies.Modules.Rentals.Models;
using Microsoft.EntityFrameworkCore;

namespace eMovies.Modules.Rentals.Persistence;

/// <summary>Rentals module database context, confined to the <c>rentals</c> schema.</summary>
public class RentalsDbContext(DbContextOptions<RentalsDbContext> options) : DbContext(options)
{
    public const string Schema = "rentals";

    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RentalsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
