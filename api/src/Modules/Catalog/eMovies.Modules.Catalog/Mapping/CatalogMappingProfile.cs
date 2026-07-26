using AutoMapper;
using eMovies.Modules.Catalog.Contracts;
using eMovies.Modules.Catalog.Dtos;
using eMovies.Modules.Catalog.Models;

namespace eMovies.Modules.Catalog.Mapping;

/// <summary>
/// AutoMapper configuration owned by the Catalog module. The host discovers this profile
/// by scanning the module assembly, so nothing outside the module needs to know it exists.
/// </summary>
public sealed class CatalogMappingProfile : Profile
{
    public CatalogMappingProfile()
    {
        CreateMap<Genre, GenreDto>()
            .ForCtorParam(nameof(GenreDto.MovieCount), o => o.MapFrom(g => g.Movies.Count));

        CreateMap<Movie, MovieDto>()
            .ForCtorParam(nameof(MovieDto.Rating), o => o.MapFrom(m => m.Rating.ToString()))
            .ForCtorParam(nameof(MovieDto.Genres), o => o.MapFrom(m => m.Genres.Select(g => g.Name).ToList()));

        CreateMap<Movie, MovieDetailDto>()
            .ForCtorParam(nameof(MovieDetailDto.Rating), o => o.MapFrom(m => m.Rating.ToString()));

        CreateMap<Movie, MovieSummary>();

        // Slug, stock levels and audit columns are derived server-side, never taken from the request.
        CreateMap<CreateMovieRequest, Movie>()
            .ForMember(m => m.Id, o => o.Ignore())
            .ForMember(m => m.Slug, o => o.Ignore())
            .ForMember(m => m.CopiesAvailable, o => o.Ignore())
            .ForMember(m => m.IsActive, o => o.Ignore())
            .ForMember(m => m.Genres, o => o.Ignore())
            .ForMember(m => m.Version, o => o.Ignore())
            .ForMember(m => m.CreatedAtUtc, o => o.Ignore())
            .ForMember(m => m.CreatedBy, o => o.Ignore())
            .ForMember(m => m.UpdatedAtUtc, o => o.Ignore())
            .ForMember(m => m.UpdatedBy, o => o.Ignore());

        CreateMap<UpdateMovieRequest, Movie>()
            .ForMember(m => m.Id, o => o.Ignore())
            .ForMember(m => m.Slug, o => o.Ignore())
            .ForMember(m => m.CopiesAvailable, o => o.Ignore())
            .ForMember(m => m.Genres, o => o.Ignore())
            .ForMember(m => m.Version, o => o.Ignore())
            .ForMember(m => m.CreatedAtUtc, o => o.Ignore())
            .ForMember(m => m.CreatedBy, o => o.Ignore())
            .ForMember(m => m.UpdatedAtUtc, o => o.Ignore())
            .ForMember(m => m.UpdatedBy, o => o.Ignore());

        CreateMap<SaveGenreRequest, Genre>()
            .ForMember(g => g.Id, o => o.Ignore())
            .ForMember(g => g.Slug, o => o.Ignore())
            .ForMember(g => g.Movies, o => o.Ignore())
            .ForMember(g => g.CreatedAtUtc, o => o.Ignore())
            .ForMember(g => g.CreatedBy, o => o.Ignore())
            .ForMember(g => g.UpdatedAtUtc, o => o.Ignore())
            .ForMember(g => g.UpdatedBy, o => o.Ignore());
    }
}
