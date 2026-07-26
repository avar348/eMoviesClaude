using AutoMapper;
using AutoMapper.QueryableExtensions;
using eMovies.Modules.Identity.Dtos;
using eMovies.Modules.Identity.Models;
using eMovies.Modules.Identity.Persistence;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Exceptions;
using eMovies.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace eMovies.Modules.Identity.Services;

internal sealed class UserProfileService(
    IdentityDbContext db,
    ICurrentUser currentUser,
    IMapper mapper,
    TimeProvider timeProvider) : IUserProfileService
{
    public async Task<CurrentUserDto> GetOrCreateCurrentAsync(CancellationToken cancellationToken = default)
    {
        var keycloakUserId = currentUser.RequireId();
        var now = timeProvider.GetUtcNow();

        var profile = await db.UserProfiles
            .FirstOrDefaultAsync(p => p.KeycloakUserId == keycloakUserId, cancellationToken);

        if (profile is null)
        {
            profile = new UserProfile
            {
                KeycloakUserId = keycloakUserId,
                UserName = currentUser.UserName ?? keycloakUserId,
                Email = currentUser.Email,
                DisplayName = currentUser.DisplayName ?? currentUser.UserName,
                LastSeenAtUtc = now,
            };

            db.UserProfiles.Add(profile);
        }
        else
        {
            // Keycloak owns these fields; keep the local copy in step on every visit.
            profile.UserName = currentUser.UserName ?? profile.UserName;
            profile.Email = currentUser.Email ?? profile.Email;
            profile.LastSeenAtUtc = now;
        }

        await db.SaveChangesAsync(cancellationToken);

        return new CurrentUserDto(mapper.Map<UserProfileDto>(profile), [.. currentUser.Roles]);
    }

    public async Task<UserProfileDto> UpdateCurrentAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var keycloakUserId = currentUser.RequireId();

        var profile = await db.UserProfiles
            .FirstOrDefaultAsync(p => p.KeycloakUserId == keycloakUserId, cancellationToken)
            ?? throw new NotFoundException(
                "No profile exists yet for this user. Call GET /api/profiles/me first.");

        mapper.Map(request, profile);
        profile.LastSeenAtUtc = timeProvider.GetUtcNow();

        await db.SaveChangesAsync(cancellationToken);

        return mapper.Map<UserProfileDto>(profile);
    }

    public async Task<PagedResult<UserProfileDto>> GetPagedAsync(
        PageQuery query,
        CancellationToken cancellationToken = default)
    {
        var profiles = db.UserProfiles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            profiles = profiles.Where(p =>
                EF.Functions.ILike(p.UserName, term) ||
                (p.Email != null && EF.Functions.ILike(p.Email, term)) ||
                (p.DisplayName != null && EF.Functions.ILike(p.DisplayName, term)));
        }

        var total = await profiles.LongCountAsync(cancellationToken);

        var items = await profiles
            .OrderBy(p => p.UserName)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .ProjectTo<UserProfileDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new PagedResult<UserProfileDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<UserProfileDto> GetByKeycloakIdAsync(
        string keycloakUserId,
        CancellationToken cancellationToken = default) =>
        await db.UserProfiles
            .AsNoTracking()
            .Where(p => p.KeycloakUserId == keycloakUserId)
            .ProjectTo<UserProfileDto>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw NotFoundException.For<UserProfile>(keycloakUserId);
}
