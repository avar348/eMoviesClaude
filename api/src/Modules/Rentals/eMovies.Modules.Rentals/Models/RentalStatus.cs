namespace eMovies.Modules.Rentals.Models;

public enum RentalStatus
{
    /// <summary>The copy is with the customer.</summary>
    Active = 0,

    /// <summary>The copy came back and the rental is closed.</summary>
    Returned = 1,

    /// <summary>Cancelled before pickup; the copy went straight back on the shelf.</summary>
    Cancelled = 2,
}
