using eMovies.Modules.Reviews.Dtos;
using eMovies.Shared.Models;

namespace eMovies.Modules.Reviews.Services;

public interface IReviewService
{
    /// <summary>
    /// Lists reviews. Anonymous and customer callers see approved reviews plus their own;
    /// staff see everything and may filter by status.
    /// </summary>
    Task<PagedResult<ReviewDto>> GetPagedAsync(ReviewQuery query, CancellationToken cancellationToken = default);

    Task<ReviewDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Average rating, review count and star distribution for one movie, from approved reviews.</summary>
    Task<MovieRatingSummaryDto> GetMovieRatingAsync(Guid movieId, CancellationToken cancellationToken = default);

    /// <summary>The caller's own review of a movie, or <c>null</c> if they have not reviewed it.</summary>
    Task<ReviewDto?> GetMyReviewForMovieAsync(Guid movieId, CancellationToken cancellationToken = default);

    Task<ReviewDto> CreateAsync(SaveReviewRequest request, CancellationToken cancellationToken = default);

    Task<ReviewDto> UpdateAsync(Guid id, SaveReviewRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Reviews waiting for a moderator, oldest first.</summary>
    Task<PagedResult<ReviewDto>> GetModerationQueueAsync(
        PageQuery query,
        CancellationToken cancellationToken = default);

    Task<ReviewDto> ApproveAsync(
        Guid id,
        ModerateReviewRequest request,
        CancellationToken cancellationToken = default);

    Task<ReviewDto> RejectAsync(
        Guid id,
        ModerateReviewRequest request,
        CancellationToken cancellationToken = default);
}
