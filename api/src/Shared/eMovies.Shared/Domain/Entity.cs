namespace eMovies.Shared.Domain;

/// <summary>Base class for persisted aggregates. Uses UUIDv7 keys so inserts stay index-friendly in Postgres.</summary>
public abstract class Entity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
}
