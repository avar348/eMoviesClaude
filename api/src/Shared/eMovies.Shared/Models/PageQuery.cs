using System.ComponentModel.DataAnnotations;

namespace eMovies.Shared.Models;

/// <summary>Common paging/sorting query string parameters shared by every module's list endpoint.</summary>
public class PageQuery
{
    private const int MaxPageSize = 100;

    private int _pageSize = 20;

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 ? 20 : Math.Min(value, MaxPageSize);
    }

    /// <summary>Free-text filter; interpretation is up to each endpoint.</summary>
    public string? Search { get; set; }

    public int Skip => (Page - 1) * PageSize;
}
