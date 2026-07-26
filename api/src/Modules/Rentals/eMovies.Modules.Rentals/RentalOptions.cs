using System.ComponentModel.DataAnnotations;

namespace eMovies.Modules.Rentals;

/// <summary>Rental policy, bound from the <c>Modules:Rentals</c> configuration section.</summary>
public sealed class RentalOptions
{
    public const string SectionName = "Modules:Rentals";

    [Range(1, 90)]
    public int DefaultRentalDays { get; set; } = 7;

    [Range(1, 90)]
    public int MaxRentalDays { get; set; } = 30;

    /// <summary>How many rentals a customer may have open at once.</summary>
    [Range(1, 50)]
    public int MaxActiveRentalsPerUser { get; set; } = 5;

    /// <summary>Multiplier applied to the daily price for each day past the due date.</summary>
    [Range(1.0, 10.0)]
    public decimal LateFeeMultiplier { get; set; } = 1.5m;
}
