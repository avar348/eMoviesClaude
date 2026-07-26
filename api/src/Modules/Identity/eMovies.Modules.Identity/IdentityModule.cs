using eMovies.Modules.Identity.Persistence;
using eMovies.Modules.Identity.Services;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace eMovies.Modules.Identity;

/// <summary>Composition root for the Identity module.</summary>
public sealed class IdentityModule : IModule
{
    public string Name => "Identity";

    public string Schema => IdentityDbContext.Schema;

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
                               ?? throw new InvalidOperationException(
                                   "Connection string 'Postgres' is not configured.");

        services.AddDbContext<IdentityDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable(IdentityDbContext.MigrationsHistoryTable, Schema);
                npgsql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
            });

            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddScoped<IUserProfileService, UserProfileService>();
    }

    public async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
