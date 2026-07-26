using AutoMapper;
using eMovies.Modules.Reviews.Dtos;
using eMovies.Modules.Reviews.Models;

namespace eMovies.Modules.Reviews.Mapping;

/// <summary>AutoMapper configuration owned by the Reviews module.</summary>
public sealed class ReviewsMappingProfile : Profile
{
    public ReviewsMappingProfile()
    {
        CreateMap<Review, ReviewDto>()
            .ForCtorParam(nameof(ReviewDto.Status), o => o.MapFrom(r => r.Status.ToString()));

        // MovieId, author and moderation fields are set by the service, never by the caller.
        CreateMap<SaveReviewRequest, Review>()
            .ForMember(r => r.Id, o => o.Ignore())
            .ForMember(r => r.MovieId, o => o.Ignore())
            .ForMember(r => r.MovieTitle, o => o.Ignore())
            .ForMember(r => r.UserId, o => o.Ignore())
            .ForMember(r => r.AuthorDisplayName, o => o.Ignore())
            .ForMember(r => r.Status, o => o.Ignore())
            .ForMember(r => r.ModeratedAtUtc, o => o.Ignore())
            .ForMember(r => r.ModeratedBy, o => o.Ignore())
            .ForMember(r => r.ModerationNote, o => o.Ignore())
            .ForMember(r => r.Version, o => o.Ignore())
            .ForMember(r => r.CreatedAtUtc, o => o.Ignore())
            .ForMember(r => r.CreatedBy, o => o.Ignore())
            .ForMember(r => r.UpdatedAtUtc, o => o.Ignore())
            .ForMember(r => r.UpdatedBy, o => o.Ignore());
    }
}
