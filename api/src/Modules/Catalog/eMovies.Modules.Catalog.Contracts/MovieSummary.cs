namespace eMovies.Modules.Catalog.Contracts;

/// <summary>
/// The slice of a movie that other modules are allowed to see. Deliberately small:
/// anything not on this record stays private to the Catalog module.
/// </summary>
public sealed record MovieSummary(
    Guid Id,
    string Title,
    decimal DailyRentalPrice,
    int CopiesAvailable,
    bool IsActive);
