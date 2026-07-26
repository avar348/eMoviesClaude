using System.ComponentModel.DataAnnotations;
using eMovies.Shared.Domain;

namespace eMovies.Modules.Catalog.Models;

/// <summary>A catalog genre, e.g. "Science Fiction". Owned by the Catalog module.</summary>
public class Genre : Entity, IAuditable
{
    [MaxLength(80)]
    public required string Name { get; set; }

    /// <summary>URL-friendly unique key, e.g. "science-fiction".</summary>
    [MaxLength(80)]
    public required string Slug { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public ICollection<Movie> Movies { get; set; } = [];

    public DateTimeOffset CreatedAtUtc { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public string? UpdatedBy { get; set; }
}
