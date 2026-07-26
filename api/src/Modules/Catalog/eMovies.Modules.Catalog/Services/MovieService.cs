using AutoMapper;
using AutoMapper.QueryableExtensions;
using eMovies.Modules.Catalog.Dtos;
using eMovies.Modules.Catalog.Models;
using eMovies.Modules.Catalog.Persistence;
using eMovies.Shared.Exceptions;
using eMovies.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace eMovies.Modules.Catalog.Services;

internal sealed class MovieService(CatalogDbContext db, IMapper mapper) : IMovieService
{
    public async Task<PagedResult<MovieDto>> GetPagedAsync(
        MovieQuery query,
        CancellationToken cancellationToken = default)
    {
        var movies = db.Movies.AsNoTracking();

        if (!query.IncludeInactive)
        {
            movies = movies.Where(m => m.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            movies = movies.Where(m =>
                EF.Functions.ILike(m.Title, term) ||
                (m.Synopsis != null && EF.Functions.ILike(m.Synopsis, term)));
        }

        if (!string.IsNullOrWhiteSpace(query.Genre))
        {
            var genreSlug = Slug.From(query.Genre);
            movies = movies.Where(m => m.Genres.Any(g => g.Slug == genreSlug));
        }

        if (query.Rating is { } rating)
        {
            movies = movies.Where(m => m.Rating == rating);
        }

        if (query.AvailableOnly == true)
        {
            movies = movies.Where(m => m.CopiesAvailable > 0);
        }

        var total = await movies.LongCountAsync(cancellationToken);

        var items = await movies
            .OrderBy(m => m.Title)
            .ThenBy(m => m.Id)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .ProjectTo<MovieDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new PagedResult<MovieDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<MovieDetailDto> GetByIdAsync(
        Guid id,
        bool includeInactive,
        CancellationToken cancellationToken = default) =>
        await ProjectDetail(m => m.Id == id, includeInactive).FirstOrDefaultAsync(cancellationToken)
        ?? throw NotFoundException.For<Movie>(id);

    public async Task<MovieDetailDto> GetBySlugAsync(
        string slug,
        bool includeInactive,
        CancellationToken cancellationToken = default) =>
        await ProjectDetail(m => m.Slug == slug, includeInactive).FirstOrDefaultAsync(cancellationToken)
        ?? throw NotFoundException.For<Movie>(slug);

    public async Task<MovieDetailDto> CreateAsync(
        CreateMovieRequest request,
        CancellationToken cancellationToken = default)
    {
        var movie = mapper.Map<Movie>(request);

        movie.Slug = await UniqueSlugAsync(Slug.From(request.Title), null, cancellationToken);
        movie.CopiesAvailable = request.CopiesOwned;
        movie.IsActive = true;
        movie.Genres = await ResolveGenresAsync(request.GenreIds, cancellationToken);

        db.Movies.Add(movie);
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(movie.Id, includeInactive: true, cancellationToken);
    }

    public async Task<MovieDetailDto> UpdateAsync(
        Guid id,
        UpdateMovieRequest request,
        CancellationToken cancellationToken = default)
    {
        var movie = await db.Movies
            .Include(m => m.Genres)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw NotFoundException.For<Movie>(id);

        // Copies already out on rental must stay accounted for.
        var copiesOnLoan = movie.CopiesOwned - movie.CopiesAvailable;
        if (request.CopiesOwned < copiesOnLoan)
        {
            throw new ConflictException(
                $"Cannot reduce the stock to {request.CopiesOwned}: {copiesOnLoan} copies are currently rented out.");
        }

        mapper.Map(request, movie);

        movie.Slug = await UniqueSlugAsync(Slug.From(request.Title), id, cancellationToken);
        movie.CopiesAvailable = request.CopiesOwned - copiesOnLoan;
        movie.Genres = await ResolveGenresAsync(request.GenreIds, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(movie.Id, includeInactive: true, cancellationToken);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var movie = await db.Movies.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
                    ?? throw NotFoundException.For<Movie>(id);

        movie.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<MovieDetailDto> ProjectDetail(
        System.Linq.Expressions.Expression<Func<Movie, bool>> predicate,
        bool includeInactive)
    {
        var movies = db.Movies.AsNoTracking().Where(predicate);

        if (!includeInactive)
        {
            movies = movies.Where(m => m.IsActive);
        }

        return movies.ProjectTo<MovieDetailDto>(mapper.ConfigurationProvider);
    }

    private async Task<List<Genre>> ResolveGenresAsync(
        IReadOnlyList<Guid> genreIds,
        CancellationToken cancellationToken)
    {
        if (genreIds.Count == 0)
        {
            return [];
        }

        var distinctIds = genreIds.Distinct().ToList();

        var genres = await db.Genres
            .Where(g => distinctIds.Contains(g.Id))
            .ToListAsync(cancellationToken);

        if (genres.Count != distinctIds.Count)
        {
            var missing = distinctIds.Except(genres.Select(g => g.Id));
            throw new BadRequestException($"Unknown genre id(s): {string.Join(", ", missing)}.");
        }

        return genres;
    }

    private async Task<string> UniqueSlugAsync(
        string baseSlug,
        Guid? currentId,
        CancellationToken cancellationToken)
    {
        var slug = baseSlug;
        var suffix = 2;

        while (await db.Movies.AnyAsync(
                   m => m.Slug == slug && (currentId == null || m.Id != currentId),
                   cancellationToken))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        return slug;
    }
}
