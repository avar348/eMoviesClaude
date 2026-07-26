namespace eMovies.Modules.Reviews.Models;

/// <summary>Where a review sits in the moderation workflow.</summary>
public enum ReviewStatus
{
    /// <summary>Submitted and waiting for a moderator. Not visible to the public.</summary>
    Pending = 0,

    /// <summary>Published: visible to everyone and counted in the movie's average rating.</summary>
    Approved = 1,

    /// <summary>Turned down by a moderator. Visible only to its author and to staff.</summary>
    Rejected = 2,
}
