using eMovies.Modules.Catalog.Dtos;
using eMovies.Modules.Catalog.Services;
using eMovies.Shared.Models;
using eMovies.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eMovies.Modules.Catalog.Controllers;

/// <summary>Manage the genres a movie can be tagged with.</summary>
[ApiController]
[Route("api/genres")]
[Tags("Catalog")]
[Produces("application/json")]
public class GenresController(IGenreService genres) : ControllerBase
{
    /// <summary>Lists genres.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<GenreDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<GenreDto>>> GetGenres(
        [FromQuery] PageQuery query,
        CancellationToken cancellationToken) =>
        Ok(await genres.GetPagedAsync(query, cancellationToken));

    /// <summary>Gets a single genre.</summary>
    [HttpGet("{id:guid}", Name = nameof(GetGenreById))]
    [AllowAnonymous]
    [ProducesResponseType<GenreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GenreDto>> GetGenreById(Guid id, CancellationToken cancellationToken) =>
        Ok(await genres.GetByIdAsync(id, cancellationToken));

    /// <summary>Creates a genre.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.ManageCatalog)]
    [ProducesResponseType<GenreDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GenreDto>> CreateGenre(
        [FromBody] SaveGenreRequest request,
        CancellationToken cancellationToken)
    {
        var genre = await genres.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetGenreById), new { id = genre.Id }, genre);
    }

    /// <summary>Renames or re-describes a genre.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.ManageCatalog)]
    [ProducesResponseType<GenreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GenreDto>> UpdateGenre(
        Guid id,
        [FromBody] SaveGenreRequest request,
        CancellationToken cancellationToken) =>
        Ok(await genres.UpdateAsync(id, request, cancellationToken));

    /// <summary>Deletes a genre. Fails with 409 while movies are still tagged with it.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.ManageCatalog)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteGenre(Guid id, CancellationToken cancellationToken)
    {
        await genres.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
