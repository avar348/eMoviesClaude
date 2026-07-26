using AutoMapper;
using AutoMapper.QueryableExtensions;
using eMovies.Modules.Catalog.Contracts;
using eMovies.Modules.Catalog.Persistence;
using Microsoft.EntityFrameworkCore;

namespace eMovies.Modules.Catalog.Services;

/// <summary>
/// Implementation of the Catalog module's published contract. Stock changes run as single
/// conditional UPDATE statements so two concurrent rentals cannot oversell the last copy.
/// </summary>
internal sealed class CatalogModuleApi(CatalogDbContext db, IMapper mapper) : ICatalogModuleApi
{
    public Task<MovieSummary?> GetMovieAsync(Guid movieId, CancellationToken cancellationToken = default) =>
        db.Movies
            .AsNoTracking()
            .Where(m => m.Id == movieId)
            .ProjectTo<MovieSummary>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(cancellationToken)!;

    public async Task<bool> TryReserveCopyAsync(Guid movieId, CancellationToken cancellationToken = default)
    {
        var updated = await db.Movies
            .Where(m => m.Id == movieId && m.IsActive && m.CopiesAvailable > 0)
            .ExecuteUpdateAsync(
                set => set.SetProperty(m => m.CopiesAvailable, m => m.CopiesAvailable - 1),
                cancellationToken);

        return updated == 1;
    }

    public async Task ReleaseCopyAsync(Guid movieId, CancellationToken cancellationToken = default) =>
        await db.Movies
            .Where(m => m.Id == movieId && m.CopiesAvailable < m.CopiesOwned)
            .ExecuteUpdateAsync(
                set => set.SetProperty(m => m.CopiesAvailable, m => m.CopiesAvailable + 1),
                cancellationToken);
}
