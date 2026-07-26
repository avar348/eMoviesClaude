using eMovies.Modules.Reviews.Dtos;
using eMovies.Modules.Reviews.Services;
using eMovies.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eMovies.Modules.Reviews.Controllers;

/// <summary>Movie-scoped read endpoints for ratings and reviews.</summary>
[ApiController]
[Route("api/movies/{movieId:guid}")]
[Tags("Reviews")]
[Produces("application/json")]
public class MovieReviewsController(IReviewService reviews) : ControllerBase
{
    /// <summary>Published reviews for one movie.</summary>
    [HttpGet("reviews")]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<ReviewDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetMovieReviews(
        Guid movieId,
        [FromQuery] ReviewQuery query,
        CancellationToken cancellationToken)
    {
        query.MovieId = movieId;
        return Ok(await reviews.GetPagedAsync(query, cancellationToken));
    }

    /// <summary>
    /// Average rating, review count and star distribution for one movie,
    /// computed from approved reviews only.
    /// </summary>
    [HttpGet("rating")]
    [AllowAnonymous]
    [ProducesResponseType<MovieRatingSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MovieRatingSummaryDto>> GetMovieRating(
        Guid movieId,
        CancellationToken cancellationToken) =>
        Ok(await reviews.GetMovieRatingAsync(movieId, cancellationToken));
}
