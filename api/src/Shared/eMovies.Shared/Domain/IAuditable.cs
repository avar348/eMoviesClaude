namespace eMovies.Shared.Domain;

/// <summary>Audit columns filled in automatically by <c>AuditableEntityInterceptor</c>.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAtUtc { get; set; }

    string? CreatedBy { get; set; }

    DateTimeOffset? UpdatedAtUtc { get; set; }

    string? UpdatedBy { get; set; }
}
