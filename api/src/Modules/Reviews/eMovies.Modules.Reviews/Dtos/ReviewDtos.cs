using System.ComponentModel.DataAnnotations;
using eMovies.Modules.Reviews.Models;
using eMovies.Shared.Models;

namespace eMovies.Modules.Reviews.Dtos;

public sealed record ReviewDto(
    Guid Id,
    Guid MovieId,
    string MovieTitle,
    string UserId,
    string? AuthorDisplayName,
    int Rating,
    string? Headline,
    string? Body,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    DateTimeOffset? ModeratedAtUtc,
    string? ModerationNote);

/// <summary>Aggregate rating for one movie, computed from approved reviews only.</summary>
public sealed record MovieRatingSummaryDto(
    Guid MovieId,
    double AverageRating,
    int ReviewCount,
    IReadOnlyDictionary<int, int> RatingDistribution);

public sealed class SaveReviewRequest
{
    /// <summary>Ignored on update — a review cannot be moved to a different movie.</summary>
    public Guid MovieId { get; init; }

    [Range(1, 10)]
    public int Rating { get; init; }

    [MaxLength(150)]
    public string? Headline { get; init; }

    [MaxLength(4000)]
    public string? Body { get; init; }
}

public sealed class ModerateReviewRequest
{
    /// <summary>Reason for the decision. Required when rejecting so the author gets an explanation.</summary>
    [MaxLength(500)]
    public string? Note { get; init; }
}

/// <summary>Query string for the review list endpoints.</summary>
public sealed class ReviewQuery : PageQuery
{
    public Guid? MovieId { get; set; }

    /// <summary>Staff-only filter. Anonymous and customer callers always see approved reviews only.</summary>
    public ReviewStatus? Status { get; set; }

    public string? UserId { get; set; }

    /// <summary>Exact star rating to filter on.</summary>
    [Range(1, 10)]
    public int? Rating { get; set; }

    /// <summary>Sort newest first (default) or by highest rating.</summary>
    public ReviewSort Sort { get; set; } = ReviewSort.Newest;
}

public enum ReviewSort
{
    Newest = 0,
    Oldest = 1,
    HighestRating = 2,
    LowestRating = 3,
}
