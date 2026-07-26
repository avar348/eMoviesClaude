using eMovies.Api.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace eMovies.Api.Extensions;

/// <summary>OpenAPI document plus a Swagger UI wired to Keycloak's authorization code flow.</summary>
public static class SwaggerExtensions
{
    private const string SecuritySchemeId = "keycloak";

    public static IServiceCollection AddOpenApiWithKeycloak(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var keycloak = configuration.GetSection(KeycloakOptions.SectionName).Get<KeycloakOptions>()
                       ?? throw new InvalidOperationException(
                           "The 'Keycloak' configuration section is missing.");

        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "eMovies API",
                Version = "v1",
                Description =
                    "Modular monolith: Catalog, Rentals and Identity modules behind one host. "
                    + "Authenticate with Keycloak to call the protected endpoints.",
            });

            options.AddSecurityDefinition(SecuritySchemeId, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Description = "Keycloak realm login (authorization code + PKCE).",
                Flows = new OpenApiOAuthFlows
                {
                    AuthorizationCode = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri(keycloak.AuthorizationUrl),
                        TokenUrl = new Uri(keycloak.TokenUrl),
                        Scopes = new Dictionary<string, string>
                        {
                            ["openid"] = "OpenID Connect sign-in",
                            ["profile"] = "User profile",
                            ["email"] = "Email address",
                        },
                    },
                },
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(SecuritySchemeId, document, null)] =
                    ["openid", "profile", "email"],
            });

            foreach (var xmlFile in Directory.GetFiles(AppContext.BaseDirectory, "eMovies.*.xml"))
            {
                options.IncludeXmlComments(xmlFile, includeControllerXmlComments: true);
            }
        });

        return services;
    }

    public static WebApplication UseOpenApiWithKeycloak(this WebApplication app)
    {
        var keycloak = app.Services.GetRequiredService<IOptions<KeycloakOptions>>().Value;

        app.UseSwagger();
        app.UseSwaggerUI(ui =>
        {
            ui.SwaggerEndpoint("/swagger/v1/swagger.json", "eMovies API v1");
            ui.DocumentTitle = "eMovies API";

            // The Swagger UI signs in as its own public client, never with the API's secret.
            ui.OAuthClientId(keycloak.SwaggerClientId);
            ui.OAuthAppName("eMovies Swagger UI");
            ui.OAuthScopes("openid", "profile", "email");
            ui.OAuthUsePkce();
        });

        return app;
    }
}
