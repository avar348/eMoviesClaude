using System.ComponentModel.DataAnnotations;
using eMovies.Shared.Domain;

namespace eMovies.Modules.Identity.Models;

/// <summary>
/// Application-side profile for a Keycloak user. Keycloak stays the system of record for
/// credentials and roles; this table only holds store preferences and a local cache of
/// the user's display fields so other queries do not have to call Keycloak.
/// </summary>
public class UserProfile : Entity, IAuditable
{
    /// <summary>The Keycloak subject ("sub") claim. Unique, and the join key used everywhere else.</summary>
    [MaxLength(64)]
    public required string KeycloakUserId { get; set; }

    [MaxLength(128)]
    public required string UserName { get; set; }

    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? DisplayName { get; set; }

    [MaxLength(10)]
    public string? PreferredLanguage { get; set; }

    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    /// <summary>Refreshed on every authenticated request that touches the profile endpoints.</summary>
    public DateTimeOffset LastSeenAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public string? UpdatedBy { get; set; }

    public uint Version { get; set; }
}
