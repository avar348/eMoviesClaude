using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace eMovies.Modules.Catalog.Persistence;

/// <summary>
/// Used by <c>dotnet ef</c> at design time so migrations can be generated from this
/// project without booting the API host. Override the connection string with
/// <c>ConnectionStrings__Postgres</c> when scaffolding against another database.
/// </summary>
public sealed class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? "Host=localhost;Port=5433;Database=emovies;Username=emovies;Password=emovies";

        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(
                CatalogDbContext.MigrationsHistoryTable,
                CatalogDbContext.Schema))
            .Options;

        return new CatalogDbContext(options);
    }
}
