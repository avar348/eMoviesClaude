using eMovies.Modules.Catalog.Dtos;
using eMovies.Shared.Models;

namespace eMovies.Modules.Catalog.Services;

public interface IMovieService
{
    Task<PagedResult<MovieDto>> GetPagedAsync(MovieQuery query, CancellationToken cancellationToken = default);

    Task<MovieDetailDto> GetByIdAsync(Guid id, bool includeInactive, CancellationToken cancellationToken = default);

    Task<MovieDetailDto> GetBySlugAsync(string slug, bool includeInactive, CancellationToken cancellationToken = default);

    Task<MovieDetailDto> CreateAsync(CreateMovieRequest request, CancellationToken cancellationToken = default);

    Task<MovieDetailDto> UpdateAsync(Guid id, UpdateMovieRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deactivates the movie. Titles are never hard-deleted because rentals reference them.</summary>
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
}
