using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace eMovies.Modules.Reviews.Persistence;

/// <summary>Design-time factory so <c>dotnet ef</c> can scaffold migrations for this module.</summary>
public sealed class ReviewsDbContextFactory : IDesignTimeDbContextFactory<ReviewsDbContext>
{
    public ReviewsDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? "Host=localhost;Port=5433;Database=emovies;Username=emovies;Password=emovies";

        var options = new DbContextOptionsBuilder<ReviewsDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(
                ReviewsDbContext.MigrationsHistoryTable,
                ReviewsDbContext.Schema))
            .Options;

        return new ReviewsDbContext(options);
    }
}
