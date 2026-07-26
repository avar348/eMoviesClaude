using eMovies.Modules.Catalog.Contracts;
using eMovies.Modules.Catalog.Persistence;
using eMovies.Modules.Catalog.Services;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace eMovies.Modules.Catalog;

/// <summary>
/// Composition root for the Catalog module. The host calls this and knows nothing about
/// the module's internals — only <see cref="ICatalogModuleApi"/> crosses the boundary.
/// </summary>
public sealed class CatalogModule : IModule
{
    public string Name => "Catalog";

    public string Schema => CatalogDbContext.Schema;

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
                               ?? throw new InvalidOperationException(
                                   "Connection string 'Postgres' is not configured.");

        services.AddDbContext<CatalogDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable(CatalogDbContext.MigrationsHistoryTable, Schema);
                npgsql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
            });

            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddScoped<IMovieService, MovieService>();
        services.AddScoped<IGenreService, GenreService>();

        // The module's published contract, consumed by Rentals.
        services.AddScoped<ICatalogModuleApi, CatalogModuleApi>();
    }

    public async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
