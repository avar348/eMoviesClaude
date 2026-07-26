namespace eMovies.Shared.Security;

/// <summary>
/// Realm roles defined in the <c>emovies</c> Keycloak realm. The JWT carries these under
/// <c>realm_access.roles</c>; the API flattens them into standard role claims at authentication time.
/// </summary>
public static class KeycloakRoles
{
    /// <summary>Full access, including catalog management and every user's rentals.</summary>
    public const string Admin = "emovies-admin";

    /// <summary>Store staff: manages the catalog and can see all rentals.</summary>
    public const string Staff = "emovies-staff";

    /// <summary>Signed-in customer: browses the catalog and manages their own rentals.</summary>
    public const string Member = "emovies-member";
}
