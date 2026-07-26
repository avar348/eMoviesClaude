using eMovies.Modules.Identity.Dtos;
using eMovies.Shared.Models;

namespace eMovies.Modules.Identity.Services;

public interface IUserProfileService
{
    /// <summary>
    /// Returns the caller's profile, creating it on first sight and refreshing the cached
    /// name/email from the access token. This is how Keycloak users get provisioned locally.
    /// </summary>
    Task<CurrentUserDto> GetOrCreateCurrentAsync(CancellationToken cancellationToken = default);

    Task<UserProfileDto> UpdateCurrentAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResult<UserProfileDto>> GetPagedAsync(
        PageQuery query,
        CancellationToken cancellationToken = default);

    Task<UserProfileDto> GetByKeycloakIdAsync(string keycloakUserId, CancellationToken cancellationToken = default);
}
