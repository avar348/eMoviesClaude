using eMovies.Modules.Catalog.Dtos;
using eMovies.Modules.Catalog.Services;
using eMovies.Shared.Models;
using eMovies.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eMovies.Modules.Catalog.Controllers;

/// <summary>Browse and manage the rentable movie catalog.</summary>
[ApiController]
[Route("api/movies")]
[Tags("Catalog")]
[Produces("application/json")]
public class MoviesController(IMovieService movies) : ControllerBase
{
    /// <summary>Lists movies. Open to anonymous visitors; only staff may include inactive titles.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<MovieDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MovieDto>>> GetMovies(
        [FromQuery] MovieQuery query,
        CancellationToken cancellationToken)
    {
        if (query.IncludeInactive && !User.IsInRole(KeycloakRoles.Staff) && !User.IsInRole(KeycloakRoles.Admin))
        {
            query.IncludeInactive = false;
        }

        return Ok(await movies.GetPagedAsync(query, cancellationToken));
    }

    /// <summary>Gets a single movie by id.</summary>
    [HttpGet("{id:guid}", Name = nameof(GetMovieById))]
    [AllowAnonymous]
    [ProducesResponseType<MovieDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MovieDetailDto>> GetMovieById(Guid id, CancellationToken cancellationToken) =>
        Ok(await movies.GetByIdAsync(id, IsStaff(), cancellationToken));

    /// <summary>Gets a single movie by its URL slug, e.g. <c>blade-runner-2049</c>.</summary>
    [HttpGet("by-slug/{slug}")]
    [AllowAnonymous]
    [ProducesResponseType<MovieDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MovieDetailDto>> GetMovieBySlug(
        string slug,
        CancellationToken cancellationToken) =>
        Ok(await movies.GetBySlugAsync(slug, IsStaff(), cancellationToken));

    /// <summary>Adds a movie to the catalog.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.ManageCatalog)]
    [ProducesResponseType<MovieDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MovieDetailDto>> CreateMovie(
        [FromBody] CreateMovieRequest request,
        CancellationToken cancellationToken)
    {
        var movie = await movies.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetMovieById), new { id = movie.Id }, movie);
    }

    /// <summary>Replaces a movie's details and genre assignments.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.ManageCatalog)]
    [ProducesResponseType<MovieDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MovieDetailDto>> UpdateMovie(
        Guid id,
        [FromBody] UpdateMovieRequest request,
        CancellationToken cancellationToken) =>
        Ok(await movies.UpdateAsync(id, request, cancellationToken));

    /// <summary>Deactivates a movie so it can no longer be rented. Rental history is preserved.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.ManageCatalog)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateMovie(Guid id, CancellationToken cancellationToken)
    {
        await movies.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    private bool IsStaff() => User.IsInRole(KeycloakRoles.Staff) || User.IsInRole(KeycloakRoles.Admin);
}
