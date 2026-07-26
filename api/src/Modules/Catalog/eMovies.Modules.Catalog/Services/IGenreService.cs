using eMovies.Modules.Catalog.Dtos;
using eMovies.Shared.Models;

namespace eMovies.Modules.Catalog.Services;

public interface IGenreService
{
    Task<PagedResult<GenreDto>> GetPagedAsync(PageQuery query, CancellationToken cancellationToken = default);

    Task<GenreDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<GenreDto> CreateAsync(SaveGenreRequest request, CancellationToken cancellationToken = default);

    Task<GenreDto> UpdateAsync(Guid id, SaveGenreRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
