using eMovies.Modules.Catalog.Models;
using Microsoft.EntityFrameworkCore;

namespace eMovies.Modules.Catalog.Persistence;

/// <summary>
/// Catalog module database context. It is confined to the <c>catalog</c> schema and
/// keeps its own migration history table, so modules migrate independently.
/// </summary>
public class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public const string Schema = "catalog";

    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public DbSet<Movie> Movies => Set<Movie>();

    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
