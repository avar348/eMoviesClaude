using eMovies.Modules.Rentals.Dtos;
using eMovies.Shared.Models;

namespace eMovies.Modules.Rentals.Services;

public interface IRentalService
{
    /// <summary>Staff view: every rental in the store.</summary>
    Task<PagedResult<RentalDto>> GetPagedAsync(RentalQuery query, CancellationToken cancellationToken = default);

    /// <summary>Customer view: only the caller's rentals.</summary>
    Task<PagedResult<RentalDto>> GetForUserAsync(
        string userId,
        RentalQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>Reads one rental. Non-staff callers may only read their own.</summary>
    Task<RentalDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RentalDto> RentAsync(CreateRentalRequest request, CancellationToken cancellationToken = default);

    Task<RentalDto> ReturnAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RentalDto> CancelAsync(Guid id, CancellationToken cancellationToken = default);
}
