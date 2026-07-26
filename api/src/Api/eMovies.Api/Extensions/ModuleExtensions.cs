using System.Text.Json.Serialization;
using eMovies.Modules.Catalog;
using eMovies.Modules.Identity;
using eMovies.Modules.Rentals;
using eMovies.Modules.Reviews;
using eMovies.Shared.Abstractions;
using Microsoft.AspNetCore.Mvc.ApplicationParts;

namespace eMovies.Api.Extensions;

/// <summary>Discovery and wiring of the modules that make up the monolith.</summary>
public static class ModuleExtensions
{
    /// <summary>
    /// The modules this host runs. Adding a module is a one-line change here plus a project
    /// reference; nothing else in the host knows the module exists.
    /// </summary>
    public static readonly IReadOnlyList<IModule> Modules =
    [
        new CatalogModule(),
        new IdentityModule(),
        new RentalsModule(),
        new ReviewsModule(),
    ];

    /// <summary>Registers every module's services, controllers and AutoMapper profiles.</summary>
    public static IServiceCollection AddModules(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        foreach (var module in Modules)
        {
            module.RegisterServices(services, configuration);
        }

        var moduleAssemblies = Modules.Select(m => m.Assembly).Distinct().ToArray();

        // One AutoMapper configuration for the whole host, built by scanning each module
        // assembly for its Profile classes.
        services.AddAutoMapper(cfg => cfg.AddMaps(moduleAssemblies));

        // Enums travel as names ("R", "Approved") in both directions, matching how the
        // DTOs already surface them and keeping the contract readable.
        var mvc = services.AddControllers()
            .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(
                new JsonStringEnumConverter()));

        // Controllers live inside the module assemblies, so register each as an application part.
        foreach (var assembly in moduleAssemblies)
        {
            mvc.PartManager.ApplicationParts.Add(new AssemblyPart(assembly));
        }

        return services;
    }

    /// <summary>
    /// Applies each module's migrations in turn. Convenient for local development and
    /// container startup; for production prefer generating SQL scripts per module.
    /// </summary>
    public static async Task MigrateModulesAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Migrations");

        foreach (var module in Modules)
        {
            logger.LogInformation("Migrating module {Module} (schema {Schema})", module.Name, module.Schema);
            await module.MigrateAsync(services, cancellationToken);
        }
    }
}
