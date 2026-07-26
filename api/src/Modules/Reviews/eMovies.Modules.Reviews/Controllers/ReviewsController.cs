using eMovies.Modules.Reviews.Dtos;
using eMovies.Modules.Reviews.Services;
using eMovies.Shared.Models;
using eMovies.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eMovies.Modules.Reviews.Controllers;

/// <summary>Customer ratings and written reviews, plus the moderation workflow.</summary>
[ApiController]
[Route("api/reviews")]
[Tags("Reviews")]
[Produces("application/json")]
public class ReviewsController(IReviewService reviews) : ControllerBase
{
    /// <summary>
    /// Lists reviews. Anonymous callers see published reviews; customers also see their own
    /// pending or rejected ones; staff see everything and can filter by status.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<ReviewDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetReviews(
        [FromQuery] ReviewQuery query,
        CancellationToken cancellationToken) =>
        Ok(await reviews.GetPagedAsync(query, cancellationToken));

    /// <summary>Gets a single review.</summary>
    [HttpGet("{id:guid}", Name = nameof(GetReviewById))]
    [AllowAnonymous]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDto>> GetReviewById(Guid id, CancellationToken cancellationToken) =>
        Ok(await reviews.GetByIdAsync(id, cancellationToken));

    /// <summary>The caller's own review of a movie, or 204 when they have not reviewed it yet.</summary>
    [HttpGet("mine")]
    [Authorize]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<ReviewDto>> GetMyReview(
        [FromQuery] Guid movieId,
        CancellationToken cancellationToken)
    {
        var review = await reviews.GetMyReviewForMovieAsync(movieId, cancellationToken);
        return review is null ? NoContent() : Ok(review);
    }

    /// <summary>
    /// Submits a rating and review. One review per customer per movie — a second attempt
    /// returns 409, so edit the existing review instead.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Policies.WriteReviews)]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReviewDto>> CreateReview(
        [FromBody] SaveReviewRequest request,
        CancellationToken cancellationToken)
    {
        var review = await reviews.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetReviewById), new { id = review.Id }, review);
    }

    /// <summary>Edits the caller's own review. With moderation on, the edit re-enters the queue.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.WriteReviews)]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ReviewDto>> UpdateReview(
        Guid id,
        [FromBody] SaveReviewRequest request,
        CancellationToken cancellationToken) =>
        Ok(await reviews.UpdateAsync(id, request, cancellationToken));

    /// <summary>Deletes a review. Customers may delete their own; moderators may delete any.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteReview(Guid id, CancellationToken cancellationToken)
    {
        await reviews.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Reviews awaiting moderation, oldest first.</summary>
    [HttpGet("moderation-queue")]
    [Authorize(Policy = Policies.ModerateReviews)]
    [ProducesResponseType<PagedResult<ReviewDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetModerationQueue(
        [FromQuery] PageQuery query,
        CancellationToken cancellationToken) =>
        Ok(await reviews.GetModerationQueueAsync(query, cancellationToken));

    /// <summary>Publishes a review and counts it towards the movie's average rating.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = Policies.ModerateReviews)]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReviewDto>> ApproveReview(
        Guid id,
        [FromBody] ModerateReviewRequest request,
        CancellationToken cancellationToken) =>
        Ok(await reviews.ApproveAsync(id, request, cancellationToken));

    /// <summary>Rejects a review. A note is required and is shown to the author.</summary>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = Policies.ModerateReviews)]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReviewDto>> RejectReview(
        Guid id,
        [FromBody] ModerateReviewRequest request,
        CancellationToken cancellationToken) =>
        Ok(await reviews.RejectAsync(id, request, cancellationToken));
}
