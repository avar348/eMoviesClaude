using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using eMovies.Shared.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eMovies.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Stands in for Keycloak during tests: turns an <c>Authorization: Bearer {token}</c> header
/// carrying one of the well-known test tokens into a signed-in principal with the matching
/// realm role, without needing a running identity provider.
/// </summary>
public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    public const string MemberToken = "member-token";
    public const string StaffToken = "staff-token";
    public const string AdminToken = "admin-token";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var value) ||
            !AuthenticationHeaderValue.TryParse(value.ToString(), out var header) ||
            !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(header.Parameter))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var role = header.Parameter switch
        {
            MemberToken => KeycloakRoles.Member,
            StaffToken => KeycloakRoles.Staff,
            AdminToken => KeycloakRoles.Admin,
            _ => null,
        };

        if (role is null)
        {
            return Task.FromResult(AuthenticateResult.Fail("Unrecognized test token."));
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, "test-user"),
                new Claim(ClaimTypes.Role, role),
            ],
            SchemeName);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
