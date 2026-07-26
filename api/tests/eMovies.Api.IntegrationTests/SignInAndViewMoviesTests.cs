using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using eMovies.Api.IntegrationTests.Infrastructure;
using eMovies.Modules.Catalog.Dtos;
using eMovies.Modules.Catalog.Models;
using eMovies.Modules.Catalog.Persistence;
using eMovies.Shared.Models;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eMovies.Api.IntegrationTests;

/// <summary>Verifies a signed-in user can view the movie catalog through the real API pipeline.</summary>
public sealed class SignInAndViewMoviesTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task SignedInMember_CanViewMovies()
    {
        var movie = NewMovie("Blade Runner 2049", isActive: true);
        await SeedAsync(movie);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuthHandler.MemberToken);

        var response = await client.GetAsync("/api/movies");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var page = await response.Content.ReadFromJsonAsync<PagedResult<MovieDto>>();

        Assert.NotNull(page);
        Assert.Contains(page!.Items, m => m.Title == movie.Title);
    }

    [Fact]
    public async Task SignedInStaff_SeesInactiveMovies_MemberDoesNot()
    {
        var inactive = NewMovie("Discontinued Title", isActive: false);
        await SeedAsync(inactive);

        using var staffClient = factory.CreateClient();
        staffClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuthHandler.StaffToken);
        var staffPage = await staffClient
            .GetFromJsonAsync<PagedResult<MovieDto>>("/api/movies?includeInactive=true");

        using var memberClient = factory.CreateClient();
        memberClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuthHandler.MemberToken);
        var memberPage = await memberClient
            .GetFromJsonAsync<PagedResult<MovieDto>>("/api/movies?includeInactive=true");

        Assert.Contains(staffPage!.Items, m => m.Title == inactive.Title);
        Assert.DoesNotContain(memberPage!.Items, m => m.Title == inactive.Title);
    }

    [Fact]
    public async Task AnonymousCaller_IsRejected()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/movies");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task SeedAsync(params Movie[] movies)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        db.Movies.AddRange(movies);
        await db.SaveChangesAsync();
    }

    private static Movie NewMovie(string title, bool isActive) => new()
    {
        Title = title,
        Slug = title.ToLowerInvariant().Replace(' ', '-'),
        DurationMinutes = 120,
        DailyRentalPrice = 2.99m,
        CopiesOwned = 3,
        CopiesAvailable = 3,
        IsActive = isActive,
        CreatedAtUtc = DateTimeOffset.UtcNow,
    };
}
