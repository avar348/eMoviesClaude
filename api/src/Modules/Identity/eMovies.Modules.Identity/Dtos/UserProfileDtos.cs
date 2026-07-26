using System.ComponentModel.DataAnnotations;

namespace eMovies.Modules.Identity.Dtos;

public sealed record UserProfileDto(
    Guid Id,
    string KeycloakUserId,
    string UserName,
    string? Email,
    string? DisplayName,
    string? PreferredLanguage,
    string? AvatarUrl,
    DateTimeOffset LastSeenAtUtc,
    DateTimeOffset CreatedAtUtc);

/// <summary>The profile plus the roles carried by the current access token.</summary>
public sealed record CurrentUserDto(UserProfileDto Profile, IReadOnlyList<string> Roles);

public sealed class UpdateProfileRequest
{
    [MaxLength(200)]
    public string? DisplayName { get; init; }

    [MaxLength(10)]
    public string? PreferredLanguage { get; init; }

    [MaxLength(500)]
    [Url]
    public string? AvatarUrl { get; init; }
}
