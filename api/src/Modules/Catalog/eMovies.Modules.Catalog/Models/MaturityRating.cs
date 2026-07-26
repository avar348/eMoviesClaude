namespace eMovies.Modules.Catalog.Models;

/// <summary>MPAA-style maturity rating. Stored as text in Postgres so the values stay readable.</summary>
public enum MaturityRating
{
    Unrated = 0,
    G = 1,
    PG = 2,
    PG13 = 3,
    R = 4,
    NC17 = 5,
}
