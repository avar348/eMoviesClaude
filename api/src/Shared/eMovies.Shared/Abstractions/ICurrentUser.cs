namespace eMovies.Shared.Abstractions;

/// <summary>
/// The Keycloak-authenticated caller behind the current request.
/// Modules depend on this instead of touching <c>HttpContext</c> directly.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Keycloak subject ("sub") claim — the stable user identifier.</summary>
    string? Id { get; }

    string? UserName { get; }

    string? Email { get; }

    string? DisplayName { get; }

    IReadOnlyCollection<string> Roles { get; }

    bool IsAuthenticated { get; }

    bool IsInRole(string role);

    /// <summary>Returns the subject id, or throws when the request is anonymous.</summary>
    string RequireId();
}
