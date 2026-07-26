using eMovies.Modules.Identity.Dtos;
using eMovies.Modules.Identity.Services;
using eMovies.Shared.Models;
using eMovies.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eMovies.Modules.Identity.Controllers;

/// <summary>Store profiles for Keycloak-authenticated users.</summary>
[ApiController]
[Route("api/profiles")]
[Tags("Identity")]
[Produces("application/json")]
[Authorize]
public class ProfilesController(IUserProfileService profiles) : ControllerBase
{
    /// <summary>
    /// Returns the caller's profile and token roles, provisioning the profile on first call.
    /// Clients should hit this straight after login.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserDto>> GetMe(CancellationToken cancellationToken) =>
        Ok(await profiles.GetOrCreateCurrentAsync(cancellationToken));

    /// <summary>Updates the caller's own display preferences. Name, email and roles stay with Keycloak.</summary>
    [HttpPut("me")]
    [ProducesResponseType<UserProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDto>> UpdateMe(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken) =>
        Ok(await profiles.UpdateCurrentAsync(request, cancellationToken));

    /// <summary>Administrator view of all known profiles.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.ManageUsers)]
    [ProducesResponseType<PagedResult<UserProfileDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<UserProfileDto>>> GetProfiles(
        [FromQuery] PageQuery query,
        CancellationToken cancellationToken) =>
        Ok(await profiles.GetPagedAsync(query, cancellationToken));

    /// <summary>Looks up a profile by Keycloak subject id.</summary>
    [HttpGet("{keycloakUserId}")]
    [Authorize(Policy = Policies.ManageUsers)]
    [ProducesResponseType<UserProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDto>> GetProfile(
        string keycloakUserId,
        CancellationToken cancellationToken) =>
        Ok(await profiles.GetByKeycloakIdAsync(keycloakUserId, cancellationToken));
}
