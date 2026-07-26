using System.ComponentModel.DataAnnotations;

namespace eMovies.Modules.Catalog.Dtos;

public sealed record GenreDto(Guid Id, string Name, string Slug, string? Description, int MovieCount);

public sealed class SaveGenreRequest
{
    [Required]
    [MaxLength(80)]
    public required string Name { get; init; }

    [MaxLength(500)]
    public string? Description { get; init; }
}
