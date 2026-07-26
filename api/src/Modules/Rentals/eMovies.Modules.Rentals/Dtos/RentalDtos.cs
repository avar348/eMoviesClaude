using System.ComponentModel.DataAnnotations;
using eMovies.Modules.Rentals.Models;
using eMovies.Shared.Models;

namespace eMovies.Modules.Rentals.Dtos;

public sealed record RentalDto(
    Guid Id,
    Guid MovieId,
    string MovieTitle,
    string UserId,
    DateTimeOffset RentedAtUtc,
    DateTimeOffset DueAtUtc,
    DateTimeOffset? ReturnedAtUtc,
    decimal DailyPrice,
    decimal? TotalCharged,
    string Status,
    bool IsOverdue,
    int DaysOverdue);

public sealed class CreateRentalRequest
{
    [Required]
    public Guid MovieId { get; init; }

    /// <summary>Days to rent for. Falls back to the configured default when omitted.</summary>
    [Range(1, 90)]
    public int? Days { get; init; }
}

/// <summary>Query string for the rental list endpoints.</summary>
public sealed class RentalQuery : PageQuery
{
    public RentalStatus? Status { get; set; }

    /// <summary>Only rentals that are open and past their due date.</summary>
    public bool OverdueOnly { get; set; }

    /// <summary>Staff-only filter; ignored on <c>/api/rentals/mine</c>.</summary>
    public string? UserId { get; set; }

    public Guid? MovieId { get; set; }
}
