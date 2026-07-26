using System.ComponentModel.DataAnnotations;

namespace eMovies.Api.Infrastructure;

/// <summary>Bound from the <c>Keycloak</c> configuration section.</summary>
public sealed class KeycloakOptions
{
    public const string SectionName = "Keycloak";

    /// <summary>
    /// Base URL the API itself uses to reach Keycloak (discovery document and JWKS).
    /// In Docker this is the service name, e.g. <c>http://keycloak:8080</c>.
    /// </summary>
    [Required]
    public required string ServerUrl { get; set; }

    /// <summary>
    /// Base URL that browsers and API clients use, e.g. <c>http://localhost:8080</c>.
    /// Defaults to <see cref="ServerUrl"/>, which is correct when the API and its callers
    /// resolve Keycloak by the same name. Set it when they do not — inside Docker the API
    /// talks to <c>keycloak:8080</c> while users sign in at <c>localhost:8080</c>, and
    /// Keycloak stamps whichever host was used into the token's <c>iss</c> claim.
    /// </summary>
    public string? PublicServerUrl { get; set; }

    /// <summary>Realm name, e.g. <c>emovies</c>.</summary>
    [Required]
    public required string Realm { get; set; }

    /// <summary>
    /// Client id this API validates tokens for. Also the key used to read client roles
    /// out of the token's <c>resource_access</c> claim.
    /// </summary>
    [Required]
    public required string ClientId { get; set; }

    /// <summary>Public client used by the Swagger UI's authorization code flow.</summary>
    public string SwaggerClientId { get; set; } = "emovies-swagger";

    /// <summary>
    /// Keycloak puts the client id in <c>azp</c> and often only <c>account</c> in <c>aud</c>.
    /// Leave this off unless the realm has a dedicated audience mapper for this API.
    /// </summary>
    public bool ValidateAudience { get; set; }

    /// <summary>Must stay true outside local development.</summary>
    public bool RequireHttpsMetadata { get; set; } = true;

    /// <summary>Realm URL as the API reaches it. Used to fetch the discovery document and keys.</summary>
    public string Authority => $"{ServerUrl.TrimEnd('/')}/realms/{Realm}";

    /// <summary>Realm URL as callers reach it. This is the issuer their tokens will carry.</summary>
    public string PublicAuthority =>
        $"{(PublicServerUrl ?? ServerUrl).TrimEnd('/')}/realms/{Realm}";

    /// <summary>
    /// Issuers accepted on an incoming token. Both are valid because the same realm
    /// stamps a different <c>iss</c> depending on the host used to obtain the token.
    /// </summary>
    public string[] ValidIssuers => Authority == PublicAuthority
        ? [Authority]
        : [Authority, PublicAuthority];

    // Browser-facing: the Swagger UI redirects the user here, so it must be the public host.
    public string AuthorizationUrl => $"{PublicAuthority}/protocol/openid-connect/auth";

    public string TokenUrl => $"{PublicAuthority}/protocol/openid-connect/token";
}
