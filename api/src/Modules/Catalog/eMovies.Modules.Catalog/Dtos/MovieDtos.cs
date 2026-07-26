using System.ComponentModel.DataAnnotations;
using eMovies.Modules.Catalog.Models;
using eMovies.Shared.Models;

namespace eMovies.Modules.Catalog.Dtos;

/// <summary>List projection — no synopsis, no audit trail.</summary>
public sealed record MovieDto(
    Guid Id,
    string Title,
    string Slug,
    DateOnly? ReleaseDate,
    int DurationMinutes,
    string Rating,
    string? Language,
    string? PosterUrl,
    decimal DailyRentalPrice,
    int CopiesAvailable,
    bool IsActive,
    IReadOnlyList<string> Genres);

/// <summary>Single-movie projection returned by GET /api/movies/{id}.</summary>
public sealed record MovieDetailDto(
    Guid Id,
    string Title,
    string Slug,
    string? Synopsis,
    DateOnly? ReleaseDate,
    int DurationMinutes,
    string Rating,
    string? Language,
    string? PosterUrl,
    decimal DailyRentalPrice,
    int CopiesOwned,
    int CopiesAvailable,
    bool IsActive,
    IReadOnlyList<GenreDto> Genres,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed class CreateMovieRequest
{
    [Required]
    [MaxLength(200)]
    public required string Title { get; init; }

    [MaxLength(4000)]
    public string? Synopsis { get; init; }

    public DateOnly? ReleaseDate { get; init; }

    [Range(1, 1000)]
    public int DurationMinutes { get; init; }

    public MaturityRating Rating { get; init; } = MaturityRating.Unrated;

    [MaxLength(60)]
    public string? Language { get; init; }

    [MaxLength(500)]
    [Url]
    public string? PosterUrl { get; init; }

    [Range(0.0, 1000.0)]
    public decimal DailyRentalPrice { get; init; }

    [Range(0, 10000)]
    public int CopiesOwned { get; init; }

    /// <summary>Genre ids to attach. Unknown ids are rejected with 400.</summary>
    public IReadOnlyList<Guid> GenreIds { get; init; } = [];
}

public sealed class UpdateMovieRequest
{
    [Required]
    [MaxLength(200)]
    public required string Title { get; init; }

    [MaxLength(4000)]
    public string? Synopsis { get; init; }

    public DateOnly? ReleaseDate { get; init; }

    [Range(1, 1000)]
    public int DurationMinutes { get; init; }

    public MaturityRating Rating { get; init; } = MaturityRating.Unrated;

    [MaxLength(60)]
    public string? Language { get; init; }

    [MaxLength(500)]
    [Url]
    public string? PosterUrl { get; init; }

    [Range(0.0, 1000.0)]
    public decimal DailyRentalPrice { get; init; }

    [Range(0, 10000)]
    public int CopiesOwned { get; init; }

    public bool IsActive { get; init; } = true;

    public IReadOnlyList<Guid> GenreIds { get; init; } = [];
}

/// <summary>Query string for GET /api/movies.</summary>
public sealed class MovieQuery : PageQuery
{
    /// <summary>Restrict to a single genre by slug, e.g. <c>?genre=thriller</c>.</summary>
    public string? Genre { get; set; }

    public MaturityRating? Rating { get; set; }

    /// <summary>When true, only movies with at least one copy on the shelf.</summary>
    public bool? AvailableOnly { get; set; }

    /// <summary>Staff-only: include deactivated movies in the results.</summary>
    public bool IncludeInactive { get; set; }
}
