namespace eMovies.Shared.Security;

/// <summary>Authorization policy names. Controllers reference these instead of raw role strings.</summary>
public static class Policies
{
    /// <summary>Create, update and delete catalog entries.</summary>
    public const string ManageCatalog = "catalog:manage";

    /// <summary>Rent and return movies (any signed-in customer).</summary>
    public const string RentMovies = "rentals:write";

    /// <summary>Read rentals belonging to other users.</summary>
    public const string ReadAllRentals = "rentals:read-all";

    /// <summary>Administer user profiles.</summary>
    public const string ManageUsers = "users:manage";

    /// <summary>Write and edit reviews (any signed-in customer).</summary>
    public const string WriteReviews = "reviews:write";

    /// <summary>Approve or reject reviews in the moderation queue.</summary>
    public const string ModerateReviews = "reviews:moderate";
}
