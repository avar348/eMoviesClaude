using AutoMapper;
using eMovies.Modules.Identity.Dtos;
using eMovies.Modules.Identity.Models;

namespace eMovies.Modules.Identity.Mapping;

/// <summary>AutoMapper configuration owned by the Identity module.</summary>
public sealed class IdentityMappingProfile : Profile
{
    public IdentityMappingProfile()
    {
        CreateMap<UserProfile, UserProfileDto>();

        // Null members are skipped so a partial update leaves untouched fields alone.
        CreateMap<UpdateProfileRequest, UserProfile>()
            .ForAllMembers(o => o.Condition((_, _, member) => member is not null));
    }
}
