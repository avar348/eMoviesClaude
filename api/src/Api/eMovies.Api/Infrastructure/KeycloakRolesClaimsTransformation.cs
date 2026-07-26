using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace eMovies.Api.Infrastructure;

/// <summary>
/// Keycloak ships roles as nested JSON (<c>realm_access.roles</c> and
/// <c>resource_access.{client}.roles</c>), which ASP.NET Core does not understand out of
/// the box. This flattens both into standard role claims so <c>[Authorize(Roles = …)]</c>
/// and role-based policies work normally.
/// </summary>
internal sealed class KeycloakRolesClaimsTransformation(IOptions<KeycloakOptions> options)
    : IClaimsTransformation
{
    private readonly KeycloakOptions _options = options.Value;

    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity { IsAuthenticated: true } identity)
        {
            return Task.FromResult(principal);
        }

        // Claims transformation can run more than once per request; make it idempotent.
        if (identity.HasClaim(c => c.Type == RolesFlattenedMarker))
        {
            return Task.FromResult(principal);
        }

        foreach (var role in ReadRealmRoles(identity).Concat(ReadClientRoles(identity)))
        {
            if (!identity.HasClaim(ClaimTypes.Role, role))
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, role));
            }
        }

        identity.AddClaim(new Claim(RolesFlattenedMarker, "true"));

        return Task.FromResult(principal);
    }

    private const string RolesFlattenedMarker = "emovies:roles_flattened";

    private static IEnumerable<string> ReadRealmRoles(ClaimsIdentity identity) =>
        ReadRoles(identity.FindFirst("realm_access")?.Value);

    private IEnumerable<string> ReadClientRoles(ClaimsIdentity identity)
    {
        var resourceAccess = identity.FindFirst("resource_access")?.Value;
        if (string.IsNullOrWhiteSpace(resourceAccess))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(resourceAccess);

            return document.RootElement.TryGetProperty(_options.ClientId, out var client)
                   && client.TryGetProperty("roles", out var roles)
                   && roles.ValueKind == JsonValueKind.Array
                ? roles.EnumerateArray()
                    .Where(r => r.ValueKind == JsonValueKind.String)
                    .Select(r => r.GetString()!)
                    .ToArray()
                : [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static IEnumerable<string> ReadRoles(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(json);

            return document.RootElement.TryGetProperty("roles", out var roles)
                   && roles.ValueKind == JsonValueKind.Array
                ? roles.EnumerateArray()
                    .Where(r => r.ValueKind == JsonValueKind.String)
                    .Select(r => r.GetString()!)
                    .ToArray()
                : [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
