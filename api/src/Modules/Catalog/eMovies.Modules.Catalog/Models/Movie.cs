using System.ComponentModel.DataAnnotations;
using eMovies.Shared.Domain;

namespace eMovies.Modules.Catalog.Models;

/// <summary>A rentable title plus its stock levels. Aggregate root of the Catalog module.</summary>
public class Movie : Entity, IAuditable
{
    [MaxLength(200)]
    public required string Title { get; set; }

    /// <summary>URL-friendly unique key, e.g. "blade-runner-2049".</summary>
    [MaxLength(220)]
    public required string Slug { get; set; }

    [MaxLength(4000)]
    public string? Synopsis { get; set; }

    public DateOnly? ReleaseDate { get; set; }

    public int DurationMinutes { get; set; }

    public MaturityRating Rating { get; set; } = MaturityRating.Unrated;

    [MaxLength(60)]
    public string? Language { get; set; }

    [MaxLength(500)]
    public string? PosterUrl { get; set; }

    public decimal DailyRentalPrice { get; set; }

    /// <summary>Total copies the store owns.</summary>
    public int CopiesOwned { get; set; }

    /// <summary>Copies currently on the shelf. Decremented when a rental is created.</summary>
    public int CopiesAvailable { get; set; }

    /// <summary>Inactive movies stay in the database but are hidden from customers and cannot be rented.</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<Genre> Genres { get; set; } = [];

    public DateTimeOffset CreatedAtUtc { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public string? UpdatedBy { get; set; }

    /// <summary>Postgres <c>xmin</c> system column, used as the optimistic concurrency token.</summary>
    public uint Version { get; set; }
}
