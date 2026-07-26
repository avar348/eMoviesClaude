using eMovies.Modules.Reviews.Models;
using Microsoft.EntityFrameworkCore;

namespace eMovies.Modules.Reviews.Persistence;

/// <summary>Reviews module database context, confined to the <c>reviews</c> schema.</summary>
public class ReviewsDbContext(DbContextOptions<ReviewsDbContext> options) : DbContext(options)
{
    public const string Schema = "reviews";

    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReviewsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
