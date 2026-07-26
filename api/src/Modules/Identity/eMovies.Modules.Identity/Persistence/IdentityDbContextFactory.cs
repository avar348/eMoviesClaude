using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace eMovies.Modules.Identity.Persistence;

/// <summary>Design-time factory so <c>dotnet ef</c> can scaffold migrations for this module.</summary>
public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? "Host=localhost;Port=5433;Database=emovies;Username=emovies;Password=emovies";

        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(
                IdentityDbContext.MigrationsHistoryTable,
                IdentityDbContext.Schema))
            .Options;

        return new IdentityDbContext(options);
    }
}
