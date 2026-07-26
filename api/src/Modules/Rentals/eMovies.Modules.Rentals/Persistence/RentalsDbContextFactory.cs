using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace eMovies.Modules.Rentals.Persistence;

/// <summary>Design-time factory so <c>dotnet ef</c> can scaffold migrations for this module.</summary>
public sealed class RentalsDbContextFactory : IDesignTimeDbContextFactory<RentalsDbContext>
{
    public RentalsDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? "Host=localhost;Port=5433;Database=emovies;Username=emovies;Password=emovies";

        var options = new DbContextOptionsBuilder<RentalsDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(
                RentalsDbContext.MigrationsHistoryTable,
                RentalsDbContext.Schema))
            .Options;

        return new RentalsDbContext(options);
    }
}
