using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace eMovies.Shared.Abstractions;

/// <summary>
/// A vertical slice of the monolith. Each module owns its models, controllers,
/// services, AutoMapper profiles and its own database schema. Modules never
/// reach into each other's tables — they talk through published contracts only.
/// </summary>
public interface IModule
{
    /// <summary>Human readable module name, also used as the Swagger tag group.</summary>
    string Name { get; }

    /// <summary>The database schema this module owns.</summary>
    string Schema { get; }

    /// <summary>Assembly holding the module's controllers and mapping profiles.</summary>
    Assembly Assembly => GetType().Assembly;

    /// <summary>Registers the module's services, DbContext and options.</summary>
    void RegisterServices(IServiceCollection services, IConfiguration configuration);

    /// <summary>Applies the module's EF Core migrations.</summary>
    Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default);
}
