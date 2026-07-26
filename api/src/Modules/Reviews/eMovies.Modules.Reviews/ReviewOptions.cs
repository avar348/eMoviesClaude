using System.ComponentModel.DataAnnotations;

namespace eMovies.Modules.Reviews;

/// <summary>Review policy, bound from the <c>Modules:Reviews</c> configuration section.</summary>
public sealed class ReviewOptions
{
    public const string SectionName = "Modules:Reviews";

    /// <summary>
    /// When true, new and edited reviews land in the moderation queue as
    /// <see cref="Models.ReviewStatus.Pending"/>. When false they publish immediately.
    /// </summary>
    public bool RequireModeration { get; set; } = true;

    /// <summary>Lowest rating a customer may give.</summary>
    [Range(1, 10)]
    public int MinRating { get; set; } = 1;

    /// <summary>Highest rating a customer may give.</summary>
    [Range(1, 10)]
    public int MaxRating { get; set; } = 5;

    /// <summary>When true, a customer may only review a movie they have actually rented.</summary>
    public bool RequireRentalToReview { get; set; }
}
