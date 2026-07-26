using System.ComponentModel.DataAnnotations;
using eMovies.Shared.Domain;

namespace eMovies.Modules.Rentals.Models;

/// <summary>
/// One copy of one movie, out with one customer. Aggregate root of the Rentals module.
/// </summary>
public class Rental : Entity, IAuditable
{
    /// <summary>
    /// Identifier of the movie in the Catalog module. Intentionally not an EF navigation:
    /// modules do not share a schema, so this is a logical reference with no FK.
    /// </summary>
    public Guid MovieId { get; set; }

    /// <summary>Title captured at rental time so history stays readable if the catalog entry changes.</summary>
    [MaxLength(200)]
    public required string MovieTitle { get; set; }

    /// <summary>Keycloak subject ("sub") of the customer.</summary>
    [MaxLength(64)]
    public required string UserId { get; set; }

    public DateTimeOffset RentedAtUtc { get; set; }

    public DateTimeOffset DueAtUtc { get; set; }

    public DateTimeOffset? ReturnedAtUtc { get; set; }

    /// <summary>Price per day, frozen at rental time.</summary>
    public decimal DailyPrice { get; set; }

    /// <summary>Final amount charged, set on return. Null while the rental is open.</summary>
    public decimal? TotalCharged { get; set; }

    public RentalStatus Status { get; set; } = RentalStatus.Active;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public string? UpdatedBy { get; set; }

    public uint Version { get; set; }
}
