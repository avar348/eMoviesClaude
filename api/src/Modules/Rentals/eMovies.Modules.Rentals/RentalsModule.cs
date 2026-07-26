using eMovies.Modules.Rentals.Persistence;
using eMovies.Modules.Rentals.Services;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace eMovies.Modules.Rentals;

/// <summary>
/// Composition root for the Rentals module. It depends on the Catalog module's published
/// contract only — the Catalog implementation is supplied by the host container.
/// </summary>
public sealed class RentalsModule : IModule
{
    public string Name => "Rentals";

    public string Schema => RentalsDbContext.Schema;

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
                               ?? throw new InvalidOperationException(
                                   "Connection string 'Postgres' is not configured.");

        services.AddDbContext<RentalsDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable(RentalsDbContext.MigrationsHistoryTable, Schema);
                npgsql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
            });

            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddOptions<RentalOptions>()
            .Bind(configuration.GetSection(RentalOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IRentalService, RentalService>();
    }

    public async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RentalsDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
