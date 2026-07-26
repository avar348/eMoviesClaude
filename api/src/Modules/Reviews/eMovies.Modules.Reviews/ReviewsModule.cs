using eMovies.Modules.Reviews.Persistence;
using eMovies.Modules.Reviews.Services;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace eMovies.Modules.Reviews;

/// <summary>
/// Composition root for the Reviews module. Like Rentals, it reaches the catalog only
/// through the Catalog module's published contract.
/// </summary>
public sealed class ReviewsModule : IModule
{
    public string Name => "Reviews";

    public string Schema => ReviewsDbContext.Schema;

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
                               ?? throw new InvalidOperationException(
                                   "Connection string 'Postgres' is not configured.");

        services.AddDbContext<ReviewsDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable(ReviewsDbContext.MigrationsHistoryTable, Schema);
                npgsql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
            });

            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddOptions<ReviewOptions>()
            .Bind(configuration.GetSection(ReviewOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IReviewService, ReviewService>();
    }

    public async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReviewsDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
