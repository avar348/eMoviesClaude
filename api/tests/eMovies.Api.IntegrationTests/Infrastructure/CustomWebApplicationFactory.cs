using eMovies.Modules.Catalog.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace eMovies.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API pipeline with the Catalog database swapped for an isolated EF Core
/// in-memory instance and Keycloak authentication swapped for <see cref="TestAuthHandler"/>,
/// so tests can sign in and hit real controllers/services without external dependencies.
/// </summary>
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"catalog-tests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Skip appsettings.Development.json, which turns on Database:MigrateOnStartup
        // against a real Postgres connection string this test host never provides.
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CatalogDbContext>>();

            // CatalogModule already registered Npgsql's provider services in this container;
            // giving the in-memory context its own internal service provider keeps the two
            // providers from colliding ("Only a single database provider can be registered").
            var inMemoryServices = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();

            services.AddDbContext<CatalogDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName);
                options.UseInternalServiceProvider(inMemoryServices);
            });

            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }
}
