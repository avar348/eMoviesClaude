using AutoMapper;
using eMovies.Modules.Rentals.Dtos;
using eMovies.Modules.Rentals.Models;

namespace eMovies.Modules.Rentals.Mapping;

/// <summary>AutoMapper configuration owned by the Rentals module.</summary>
public sealed class RentalsMappingProfile : Profile
{
    public RentalsMappingProfile()
    {
        // Overdue state is derived at read time rather than stored, so a rental that
        // crosses its due date needs no background job to stay correct.
        CreateMap<Rental, RentalDto>()
            .ForCtorParam(nameof(RentalDto.Status), o => o.MapFrom(r => r.Status.ToString()))
            .ForCtorParam(nameof(RentalDto.IsOverdue), o => o.MapFrom(r =>
                r.Status == RentalStatus.Active && r.DueAtUtc < DateTimeOffset.UtcNow))
            .ForCtorParam(nameof(RentalDto.DaysOverdue), o => o.MapFrom(r =>
                r.Status == RentalStatus.Active && r.DueAtUtc < DateTimeOffset.UtcNow
                    ? (int)(DateTimeOffset.UtcNow - r.DueAtUtc).TotalDays
                    : 0));
    }
}
