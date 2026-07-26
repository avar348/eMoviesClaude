using eMovies.Modules.Identity.Models;
using Microsoft.EntityFrameworkCore;

namespace eMovies.Modules.Identity.Persistence;

/// <summary>Identity module database context, confined to the <c>identity</c> schema.</summary>
public class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public const string Schema = "identity";

    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
