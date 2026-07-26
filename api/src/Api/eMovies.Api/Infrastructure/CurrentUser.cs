using System.Security.Claims;
using eMovies.Shared.Abstractions;

namespace eMovies.Api.Infrastructure;

/// <summary>
/// Reads the caller's identity out of the validated Keycloak access token. This is the
/// only place in the solution that touches <c>HttpContext</c> for identity.
/// </summary>
internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public string? Id => Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? Principal?.FindFirstValue("sub");

    public string? UserName => Principal?.FindFirstValue("preferred_username")
                               ?? Principal?.Identity?.Name;

    public string? Email => Principal?.FindFirstValue(ClaimTypes.Email)
                            ?? Principal?.FindFirstValue("email");

    public string? DisplayName => Principal?.FindFirstValue("name")
                                  ?? Principal?.FindFirstValue("given_name");

    public IReadOnlyCollection<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct().ToArray() ?? [];

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;

    public string RequireId() =>
        Id ?? throw new UnauthorizedAccessException("The request is not authenticated.");
}
