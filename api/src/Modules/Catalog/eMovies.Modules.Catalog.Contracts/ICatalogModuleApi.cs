namespace eMovies.Modules.Catalog.Contracts;

/// <summary>
/// The Catalog module's public surface. This is the only way another module may reach
/// catalog data — no cross-module DbContext access and no cross-schema joins.
/// </summary>
public interface ICatalogModuleApi
{
    /// <summary>Returns the movie summary, or <c>null</c> when no such movie exists.</summary>
    Task<MovieSummary?> GetMovieAsync(Guid movieId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically takes one copy out of stock. Returns <c>false</c> when the movie is
    /// inactive, unknown, or has no copies left.
    /// </summary>
    Task<bool> TryReserveCopyAsync(Guid movieId, CancellationToken cancellationToken = default);

    /// <summary>Puts a copy back into stock when a rental is returned or cancelled.</summary>
    Task ReleaseCopyAsync(Guid movieId, CancellationToken cancellationToken = default);
}
