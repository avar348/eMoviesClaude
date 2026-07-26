using AutoMapper;
using AutoMapper.QueryableExtensions;
using eMovies.Modules.Catalog.Dtos;
using eMovies.Modules.Catalog.Models;
using eMovies.Modules.Catalog.Persistence;
using eMovies.Shared.Exceptions;
using eMovies.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace eMovies.Modules.Catalog.Services;

internal sealed class GenreService(CatalogDbContext db, IMapper mapper) : IGenreService
{
    public async Task<PagedResult<GenreDto>> GetPagedAsync(
        PageQuery query,
        CancellationToken cancellationToken = default)
    {
        var genres = db.Genres.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            genres = genres.Where(g => EF.Functions.ILike(g.Name, term));
        }

        var total = await genres.LongCountAsync(cancellationToken);

        var items = await genres
            .OrderBy(g => g.Name)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .ProjectTo<GenreDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new PagedResult<GenreDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<GenreDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Genres
            .AsNoTracking()
            .Where(g => g.Id == id)
            .ProjectTo<GenreDto>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw NotFoundException.For<Genre>(id);

    public async Task<GenreDto> CreateAsync(
        SaveGenreRequest request,
        CancellationToken cancellationToken = default)
    {
        var genre = mapper.Map<Genre>(request);
        genre.Slug = await UniqueSlugAsync(Slug.From(request.Name), null, cancellationToken);

        db.Genres.Add(genre);
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(genre.Id, cancellationToken);
    }

    public async Task<GenreDto> UpdateAsync(
        Guid id,
        SaveGenreRequest request,
        CancellationToken cancellationToken = default)
    {
        var genre = await db.Genres.FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
                    ?? throw NotFoundException.For<Genre>(id);

        mapper.Map(request, genre);
        genre.Slug = await UniqueSlugAsync(Slug.From(request.Name), id, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(genre.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var genre = await db.Genres
            .Include(g => g.Movies)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw NotFoundException.For<Genre>(id);

        if (genre.Movies.Count > 0)
        {
            throw new ConflictException(
                $"Genre '{genre.Name}' is still assigned to {genre.Movies.Count} movie(s).");
        }

        db.Genres.Remove(genre);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<string> UniqueSlugAsync(
        string baseSlug,
        Guid? currentId,
        CancellationToken cancellationToken)
    {
        var slug = baseSlug;
        var suffix = 2;

        while (await db.Genres.AnyAsync(
                   g => g.Slug == slug && (currentId == null || g.Id != currentId),
                   cancellationToken))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        return slug;
    }
}
