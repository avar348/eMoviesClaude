using eMovies.Modules.Rentals.Dtos;
using eMovies.Modules.Rentals.Services;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Models;
using eMovies.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eMovies.Modules.Rentals.Controllers;

/// <summary>Rent movies, return them, and review rental history.</summary>
[ApiController]
[Route("api/rentals")]
[Tags("Rentals")]
[Produces("application/json")]
[Authorize]
public class RentalsController(IRentalService rentals, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Staff view of every rental in the store.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.ReadAllRentals)]
    [ProducesResponseType<PagedResult<RentalDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<RentalDto>>> GetRentals(
        [FromQuery] RentalQuery query,
        CancellationToken cancellationToken) =>
        Ok(await rentals.GetPagedAsync(query, cancellationToken));

    /// <summary>The signed-in customer's own rentals.</summary>
    [HttpGet("mine")]
    [ProducesResponseType<PagedResult<RentalDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<RentalDto>>> GetMyRentals(
        [FromQuery] RentalQuery query,
        CancellationToken cancellationToken) =>
        Ok(await rentals.GetForUserAsync(currentUser.RequireId(), query, cancellationToken));

    /// <summary>Gets one rental. Customers may only read their own.</summary>
    [HttpGet("{id:guid}", Name = nameof(GetRentalById))]
    [ProducesResponseType<RentalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RentalDto>> GetRentalById(Guid id, CancellationToken cancellationToken) =>
        Ok(await rentals.GetByIdAsync(id, cancellationToken));

    /// <summary>Rents a movie, taking one copy off the shelf.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.RentMovies)]
    [ProducesResponseType<RentalDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RentalDto>> RentMovie(
        [FromBody] CreateRentalRequest request,
        CancellationToken cancellationToken)
    {
        var rental = await rentals.RentAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetRentalById), new { id = rental.Id }, rental);
    }

    /// <summary>Returns a rented movie and settles the charge, including any late fee.</summary>
    [HttpPost("{id:guid}/return")]
    [ProducesResponseType<RentalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RentalDto>> ReturnMovie(Guid id, CancellationToken cancellationToken) =>
        Ok(await rentals.ReturnAsync(id, cancellationToken));

    /// <summary>Cancels an open rental at no charge and puts the copy back on the shelf.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<RentalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RentalDto>> CancelRental(Guid id, CancellationToken cancellationToken) =>
        Ok(await rentals.CancelAsync(id, cancellationToken));
}
