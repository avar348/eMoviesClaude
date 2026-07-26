using System.ComponentModel.DataAnnotations;
using eMovies.Shared.Domain;

namespace eMovies.Modules.Reviews.Models;

/// <summary>
/// One customer's rating and written review of one movie. Aggregate root of the Reviews module.
/// A unique index on (MovieId, UserId) enforces one review per user per movie.
/// </summary>
public class Review : Entity, IAuditable
{
    /// <summary>Logical reference to the Catalog module. No FK: modules own separate schemas.</summary>
    public Guid MovieId { get; set; }

    /// <summary>Title captured at submission time so moderation queues read well without a cross-module call.</summary>
    [MaxLength(200)]
    public required string MovieTitle { get; set; }

    /// <summary>Keycloak subject ("sub") of the reviewer.</summary>
    [MaxLength(64)]
    public required string UserId { get; set; }

    /// <summary>Display name shown next to a published review.</summary>
    [MaxLength(200)]
    public string? AuthorDisplayName { get; set; }

    /// <summary>Star rating from 1 to 5. Enforced by a check constraint as well as by validation.</summary>
    public int Rating { get; set; }

    [MaxLength(150)]
    public string? Headline { get; set; }

    [MaxLength(4000)]
    public string? Body { get; set; }

    public ReviewStatus Status { get; set; } = ReviewStatus.Pending;

    public DateTimeOffset? ModeratedAtUtc { get; set; }

    /// <summary>Keycloak subject of the moderator who last actioned this review.</summary>
    [MaxLength(64)]
    public string? ModeratedBy { get; set; }

    /// <summary>Moderator's reason, shown to the author when a review is rejected.</summary>
    [MaxLength(500)]
    public string? ModerationNote { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public string? UpdatedBy { get; set; }

    public uint Version { get; set; }
}
