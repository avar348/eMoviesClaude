using AutoMapper;
using AutoMapper.QueryableExtensions;
using eMovies.Modules.Catalog.Contracts;
using eMovies.Modules.Rentals.Dtos;
using eMovies.Modules.Rentals.Models;
using eMovies.Modules.Rentals.Persistence;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Exceptions;
using eMovies.Shared.Models;
using eMovies.Shared.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eMovies.Modules.Rentals.Services;

internal sealed class RentalService(
    RentalsDbContext db,
    ICatalogModuleApi catalog,
    ICurrentUser currentUser,
    IMapper mapper,
    IOptions<RentalOptions> options,
    TimeProvider timeProvider,
    ILogger<RentalService> logger) : IRentalService
{
    private readonly RentalOptions _options = options.Value;

    public async Task<PagedResult<RentalDto>> GetPagedAsync(
        RentalQuery query,
        CancellationToken cancellationToken = default) =>
        await QueryAsync(query, userId: query.UserId, cancellationToken);

    public async Task<PagedResult<RentalDto>> GetForUserAsync(
        string userId,
        RentalQuery query,
        CancellationToken cancellationToken = default) =>
        await QueryAsync(query, userId, cancellationToken);

    public async Task<RentalDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rental = await db.Rentals.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw NotFoundException.For<Rental>(id);

        EnsureCallerMaySee(rental);

        return mapper.Map<RentalDto>(rental);
    }

    public async Task<RentalDto> RentAsync(
        CreateRentalRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireId();
        var days = request.Days ?? _options.DefaultRentalDays;

        if (days > _options.MaxRentalDays)
        {
            throw new BadRequestException(
                $"A movie can be rented for at most {_options.MaxRentalDays} days.");
        }

        var activeCount = await db.Rentals.CountAsync(
            r => r.UserId == userId && r.Status == RentalStatus.Active,
            cancellationToken);

        if (activeCount >= _options.MaxActiveRentalsPerUser)
        {
            throw new ConflictException(
                $"You already have {activeCount} open rentals (limit {_options.MaxActiveRentalsPerUser}). " +
                "Return a movie before renting another.");
        }

        // Cross-module call: Rentals never touches the catalog schema itself.
        var movie = await catalog.GetMovieAsync(request.MovieId, cancellationToken)
                    ?? throw new NotFoundException($"Movie '{request.MovieId}' was not found.");

        if (!movie.IsActive)
        {
            throw new ConflictException($"'{movie.Title}' is no longer available for rent.");
        }

        if (await db.Rentals.AnyAsync(
                r => r.UserId == userId && r.MovieId == movie.Id && r.Status == RentalStatus.Active,
                cancellationToken))
        {
            throw new ConflictException($"You already have '{movie.Title}' out on rental.");
        }

        if (!await catalog.TryReserveCopyAsync(movie.Id, cancellationToken))
        {
            throw new ConflictException($"No copies of '{movie.Title}' are on the shelf right now.");
        }

        var now = timeProvider.GetUtcNow();

        var rental = new Rental
        {
            MovieId = movie.Id,
            MovieTitle = movie.Title,
            UserId = userId,
            RentedAtUtc = now,
            DueAtUtc = now.AddDays(days),
            DailyPrice = movie.DailyRentalPrice,
            Status = RentalStatus.Active,
        };

        db.Rentals.Add(rental);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // The copy is reserved in another module's transaction, so put it back by hand.
            logger.LogError(ex, "Failed to persist rental for movie {MovieId}; releasing the reserved copy.", movie.Id);
            await catalog.ReleaseCopyAsync(movie.Id, CancellationToken.None);
            throw;
        }

        return mapper.Map<RentalDto>(rental);
    }

    public async Task<RentalDto> ReturnAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rental = await db.Rentals.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                     ?? throw NotFoundException.For<Rental>(id);

        EnsureCallerMaySee(rental);

        if (rental.Status != RentalStatus.Active)
        {
            throw new ConflictException($"Rental '{id}' is already {rental.Status.ToString().ToLowerInvariant()}.");
        }

        var now = timeProvider.GetUtcNow();

        rental.ReturnedAtUtc = now;
        rental.Status = RentalStatus.Returned;
        rental.TotalCharged = CalculateCharge(rental, now);

        await db.SaveChangesAsync(cancellationToken);
        await catalog.ReleaseCopyAsync(rental.MovieId, cancellationToken);

        return mapper.Map<RentalDto>(rental);
    }

    public async Task<RentalDto> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rental = await db.Rentals.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                     ?? throw NotFoundException.For<Rental>(id);

        EnsureCallerMaySee(rental);

        if (rental.Status != RentalStatus.Active)
        {
            throw new ConflictException($"Rental '{id}' is already {rental.Status.ToString().ToLowerInvariant()}.");
        }

        rental.Status = RentalStatus.Cancelled;
        rental.ReturnedAtUtc = timeProvider.GetUtcNow();
        rental.TotalCharged = 0m;

        await db.SaveChangesAsync(cancellationToken);
        await catalog.ReleaseCopyAsync(rental.MovieId, cancellationToken);

        return mapper.Map<RentalDto>(rental);
    }

    /// <summary>Full days at the standard rate, plus a surcharge for every day past the due date.</summary>
    private decimal CalculateCharge(Rental rental, DateTimeOffset returnedAt)
    {
        var billedDays = Math.Max(1, (int)Math.Ceiling((rental.DueAtUtc - rental.RentedAtUtc).TotalDays));
        var total = billedDays * rental.DailyPrice;

        var lateDays = (int)Math.Ceiling((returnedAt - rental.DueAtUtc).TotalDays);
        if (lateDays > 0)
        {
            total += lateDays * rental.DailyPrice * _options.LateFeeMultiplier;
        }

        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    private async Task<PagedResult<RentalDto>> QueryAsync(
        RentalQuery query,
        string? userId,
        CancellationToken cancellationToken)
    {
        var rentals = db.Rentals.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(userId))
        {
            rentals = rentals.Where(r => r.UserId == userId);
        }

        if (query.Status is { } status)
        {
            rentals = rentals.Where(r => r.Status == status);
        }

        if (query.MovieId is { } movieId)
        {
            rentals = rentals.Where(r => r.MovieId == movieId);
        }

        if (query.OverdueOnly)
        {
            var now = timeProvider.GetUtcNow();
            rentals = rentals.Where(r => r.Status == RentalStatus.Active && r.DueAtUtc < now);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            rentals = rentals.Where(r => EF.Functions.ILike(r.MovieTitle, term));
        }

        var total = await rentals.LongCountAsync(cancellationToken);

        var items = await rentals
            .OrderByDescending(r => r.RentedAtUtc)
            .ThenBy(r => r.Id)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .ProjectTo<RentalDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new PagedResult<RentalDto>(items, query.Page, query.PageSize, total);
    }

    private void EnsureCallerMaySee(Rental rental)
    {
        var isStaff = currentUser.IsInRole(KeycloakRoles.Staff) || currentUser.IsInRole(KeycloakRoles.Admin);

        if (!isStaff && rental.UserId != currentUser.Id)
        {
            throw new ForbiddenException("This rental belongs to another customer.");
        }
    }
}
