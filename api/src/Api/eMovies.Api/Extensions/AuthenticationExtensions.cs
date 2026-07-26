using System.Security.Claims;
using eMovies.Api.Infrastructure;
using eMovies.Shared.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace eMovies.Api.Extensions;

/// <summary>Keycloak bearer-token authentication and the API's authorization policies.</summary>
public static class AuthenticationExtensions
{
    public static IServiceCollection AddKeycloakAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<KeycloakOptions>()
            .Bind(configuration.GetSection(KeycloakOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var keycloak = configuration.GetSection(KeycloakOptions.SectionName).Get<KeycloakOptions>()
                       ?? throw new InvalidOperationException(
                           "The 'Keycloak' configuration section is missing.");

        services.AddSingleton<IClaimsTransformation, KeycloakRolesClaimsTransformation>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Discovery document: {ServerUrl}/realms/{Realm}/.well-known/openid-configuration
                options.Authority = keycloak.Authority;
                options.Audience = keycloak.ClientId;
                options.RequireHttpsMetadata = keycloak.RequireHttpsMetadata;
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuers = keycloak.ValidIssuers,
                    ValidateAudience = keycloak.ValidateAudience,
                    ValidAudiences = [keycloak.ClientId, "account"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "preferred_username",
                    RoleClaimType = ClaimTypes.Role,
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        context.HttpContext
                            .RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("Authentication")
                            .LogWarning("Token validation failed: {Reason}", context.Exception.Message);

                        return Task.CompletedTask;
                    },
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(Policies.ManageCatalog, policy =>
                policy.RequireRole(KeycloakRoles.Admin, KeycloakRoles.Staff));

            options.AddPolicy(Policies.ReadAllRentals, policy =>
                policy.RequireRole(KeycloakRoles.Admin, KeycloakRoles.Staff));

            options.AddPolicy(Policies.RentMovies, policy =>
                policy.RequireRole(KeycloakRoles.Admin, KeycloakRoles.Staff, KeycloakRoles.Member));

            options.AddPolicy(Policies.ManageUsers, policy =>
                policy.RequireRole(KeycloakRoles.Admin));

            options.AddPolicy(Policies.WriteReviews, policy =>
                policy.RequireRole(KeycloakRoles.Admin, KeycloakRoles.Staff, KeycloakRoles.Member));

            options.AddPolicy(Policies.ModerateReviews, policy =>
                policy.RequireRole(KeycloakRoles.Admin, KeycloakRoles.Staff));

            // Endpoints are protected by default; anonymous access is opt-in per action.
            options.FallbackPolicy = options.DefaultPolicy;
        });

        return services;
    }
}
