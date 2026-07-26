using AutoMapper;
using AutoMapper.QueryableExtensions;
using eMovies.Modules.Catalog.Contracts;
using eMovies.Modules.Reviews.Dtos;
using eMovies.Modules.Reviews.Models;
using eMovies.Modules.Reviews.Persistence;
using eMovies.Shared.Abstractions;
using eMovies.Shared.Exceptions;
using eMovies.Shared.Models;
using eMovies.Shared.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace eMovies.Modules.Reviews.Services;

internal sealed class ReviewService(
    ReviewsDbContext db,
    ICatalogModuleApi catalog,
    ICurrentUser currentUser,
    IMapper mapper,
    IOptions<ReviewOptions> options,
    TimeProvider timeProvider) : IReviewService
{
    private const string UniqueViolation = "23505";

    private readonly ReviewOptions _options = options.Value;

    private bool IsModerator =>
        currentUser.IsInRole(KeycloakRoles.Admin) || currentUser.IsInRole(KeycloakRoles.Staff);

    public async Task<PagedResult<ReviewDto>> GetPagedAsync(
        ReviewQuery query,
        CancellationToken cancellationToken = default)
    {
        var reviews = ApplyVisibility(db.Reviews.AsNoTracking(), query.Status);

        if (query.MovieId is { } movieId)
        {
            reviews = reviews.Where(r => r.MovieId == movieId);
        }

        if (!string.IsNullOrWhiteSpace(query.UserId))
        {
            reviews = reviews.Where(r => r.UserId == query.UserId);
        }

        if (query.Rating is { } rating)
        {
            reviews = reviews.Where(r => r.Rating == rating);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            reviews = reviews.Where(r =>
                (r.Headline != null && EF.Functions.ILike(r.Headline, term)) ||
                (r.Body != null && EF.Functions.ILike(r.Body, term)) ||
                EF.Functions.ILike(r.MovieTitle, term));
        }

        reviews = query.Sort switch
        {
            ReviewSort.Oldest => reviews.OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id),
            ReviewSort.HighestRating => reviews.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAtUtc),
            ReviewSort.LowestRating => reviews.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAtUtc),
            _ => reviews.OrderByDescending(r => r.CreatedAtUtc).ThenBy(r => r.Id),
        };

        var total = await reviews.LongCountAsync(cancellationToken);

        var items = await reviews
            .Skip(query.Skip)
            .Take(query.PageSize)
            .ProjectTo<ReviewDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new PagedResult<ReviewDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<ReviewDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var review = await db.Reviews.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw NotFoundException.For<Review>(id);

        // An unpublished review is visible only to its author and to moderators.
        if (review.Status != ReviewStatus.Approved && !IsModerator && review.UserId != currentUser.Id)
        {
            throw NotFoundException.For<Review>(id);
        }

        return mapper.Map<ReviewDto>(review);
    }

    public async Task<MovieRatingSummaryDto> GetMovieRatingAsync(
        Guid movieId,
        CancellationToken cancellationToken = default)
    {
        // Only published reviews count towards a movie's public rating.
        var buckets = await db.Reviews
            .AsNoTracking()
            .Where(r => r.MovieId == movieId && r.Status == ReviewStatus.Approved)
            .GroupBy(r => r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var distribution = Enumerable
            .Range(_options.MinRating, Math.Max(1, _options.MaxRating - _options.MinRating + 1))
            .ToDictionary(star => star, star => buckets.FirstOrDefault(b => b.Rating == star)?.Count ?? 0);

        var count = buckets.Sum(b => b.Count);
        var average = count == 0
            ? 0d
            : Math.Round(buckets.Sum(b => (double)b.Rating * b.Count) / count, 2);

        return new MovieRatingSummaryDto(movieId, average, count, distribution);
    }

    public async Task<ReviewDto?> GetMyReviewForMovieAsync(
        Guid movieId,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireId();

        return await db.Reviews.AsNoTracking()
            .Where(r => r.MovieId == movieId && r.UserId == userId)
            .ProjectTo<ReviewDto>(mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ReviewDto> CreateAsync(
        SaveReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireId();
        EnsureRatingInRange(request.Rating);

        // Cross-module call: Reviews never reads the catalog schema directly.
        var movie = await catalog.GetMovieAsync(request.MovieId, cancellationToken)
                    ?? throw new NotFoundException($"Movie '{request.MovieId}' was not found.");

        var review = mapper.Map<Review>(request);

        review.MovieId = movie.Id;
        review.MovieTitle = movie.Title;
        review.UserId = userId;
        review.AuthorDisplayName = currentUser.DisplayName ?? currentUser.UserName;
        review.Status = _options.RequireModeration ? ReviewStatus.Pending : ReviewStatus.Approved;

        if (!_options.RequireModeration)
        {
            review.ModeratedAtUtc = timeProvider.GetUtcNow();
        }

        db.Reviews.Add(review);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // The unique index caught a second review from the same user for this movie.
            throw new ConflictException(
                $"You have already reviewed '{movie.Title}'. Edit your existing review instead.");
        }

        return mapper.Map<ReviewDto>(review);
    }

    public async Task<ReviewDto> UpdateAsync(
        Guid id,
        SaveReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureRatingInRange(request.Rating);

        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                     ?? throw NotFoundException.For<Review>(id);

        // Moderators can delete a review but not rewrite someone else's words.
        if (review.UserId != currentUser.Id)
        {
            throw new ForbiddenException("You can only edit your own review.");
        }

        mapper.Map(request, review);

        if (_options.RequireModeration)
        {
            // Edited text has to be looked at again before it goes back on the site.
            review.Status = ReviewStatus.Pending;
            review.ModeratedAtUtc = null;
            review.ModeratedBy = null;
            review.ModerationNote = null;
        }

        await db.SaveChangesAsync(cancellationToken);

        return mapper.Map<ReviewDto>(review);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                     ?? throw NotFoundException.For<Review>(id);

        if (review.UserId != currentUser.Id && !IsModerator)
        {
            throw new ForbiddenException("You can only delete your own review.");
        }

        db.Reviews.Remove(review);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<ReviewDto>> GetModerationQueueAsync(
        PageQuery query,
        CancellationToken cancellationToken = default)
    {
        var pending = db.Reviews.AsNoTracking().Where(r => r.Status == ReviewStatus.Pending);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            pending = pending.Where(r => EF.Functions.ILike(r.MovieTitle, term));
        }

        var total = await pending.LongCountAsync(cancellationToken);

        var items = await pending
            .OrderBy(r => r.CreatedAtUtc)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .ProjectTo<ReviewDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new PagedResult<ReviewDto>(items, query.Page, query.PageSize, total);
    }

    public Task<ReviewDto> ApproveAsync(
        Guid id,
        ModerateReviewRequest request,
        CancellationToken cancellationToken = default) =>
        ModerateAsync(id, ReviewStatus.Approved, request.Note, cancellationToken);

    public Task<ReviewDto> RejectAsync(
        Guid id,
        ModerateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Note))
        {
            throw new BadRequestException("A rejection note is required so the author knows what to change.");
        }

        return ModerateAsync(id, ReviewStatus.Rejected, request.Note, cancellationToken);
    }

    private async Task<ReviewDto> ModerateAsync(
        Guid id,
        ReviewStatus status,
        string? note,
        CancellationToken cancellationToken)
    {
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                     ?? throw NotFoundException.For<Review>(id);

        if (review.Status == status)
        {
            throw new ConflictException($"Review '{id}' is already {status.ToString().ToLowerInvariant()}.");
        }

        review.Status = status;
        review.ModeratedAtUtc = timeProvider.GetUtcNow();
        review.ModeratedBy = currentUser.Id;
        review.ModerationNote = note;

        await db.SaveChangesAsync(cancellationToken);

        return mapper.Map<ReviewDto>(review);
    }

    /// <summary>
    /// Restricts a query to what the caller is allowed to see: staff see everything,
    /// everyone else sees approved reviews plus their own.
    /// </summary>
    private IQueryable<Review> ApplyVisibility(IQueryable<Review> reviews, ReviewStatus? requestedStatus)
    {
        if (IsModerator)
        {
            return requestedStatus is { } status ? reviews.Where(r => r.Status == status) : reviews;
        }

        var userId = currentUser.Id;

        return userId is null
            ? reviews.Where(r => r.Status == ReviewStatus.Approved)
            : reviews.Where(r => r.Status == ReviewStatus.Approved || r.UserId == userId);
    }

    private void EnsureRatingInRange(int rating)
    {
        if (rating < _options.MinRating || rating > _options.MaxRating)
        {
            throw new BadRequestException(
                $"Rating must be between {_options.MinRating} and {_options.MaxRating}.");
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: UniqueViolation };
}
