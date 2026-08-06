using System.Net;
using System.Net.Http.Json;
using System.Globalization;
using System.Text.Json;
using GigPlanner.Api.Contracts;

namespace GigPlanner.Api.Tests;

public sealed class ContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task CatalogueIsSeededFromTheFrontendMock()
    {
        var response = await _client.GetAsync("/api/v1/events?to=2026-09-30T23%3A59%3A59Z&pageSize=50");

        response.EnsureSuccessStatusCode();
        var page = await response.Content.ReadFromJsonAsync<PagedEventsDto>();
        Assert.NotNull(page);
        Assert.Equal(12, page.TotalItems);
        Assert.Equal("Paul Kelly: From St Kilda to Sydney", page.Items[0].Name);
        Assert.Equal("folk", page.Items[0].Genre);
    }

    [Fact]
    public async Task CurrentUserReflectsTheDevelopmentRoleHeader()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        request.Headers.Add("X-Mock-Role", "admin");

        var response = await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        var user = await response.Content.ReadFromJsonAsync<CurrentUserDto>();
        Assert.NotNull(user);
        Assert.Contains("user", user.Roles);
        Assert.Contains("admin", user.Roles);
    }

    [Fact]
    public async Task EventWritesRequireTheAdminRole()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/events", ValidEvent());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task AdminCanCreateAndReadAnEventWithoutContractChanges()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/events")
        {
            Content = JsonContent.Create(ValidEvent())
        };
        request.Headers.Add("X-Mock-Role", "admin");

        var createResponse = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<EventDto>();
        Assert.NotNull(created);
        var fetched = await _client.GetFromJsonAsync<EventDto>($"/api/v1/events/{created.Id}");
        Assert.Equal(created, fetched);
    }

    [Fact]
    public async Task FavouritesAndWeekendPlansAreDurablePerUser()
    {
        var eventId = Guid.Parse("10000000-0000-4000-8000-000000000001");
        var favouriteResponse = await _client.PostAsJsonAsync(
            "/api/v1/me/favourites",
            new AddFavouriteRequest(eventId));
        var planResponse = await _client.PostAsJsonAsync(
            "/api/v1/me/plans/2026-08-07/events",
            new AddWeekendPlanEntryRequest(eventId, "Doors at nine"));

        Assert.Equal(HttpStatusCode.Created, favouriteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, planResponse.StatusCode);

        var favourites = await _client.GetFromJsonAsync<FavouriteDto[]>("/api/v1/me/favourites");
        var plan = await _client.GetFromJsonAsync<WeekendPlanDto>("/api/v1/me/plans/2026-08-07");
        Assert.Single(favourites!);
        Assert.Single(plan!.Entries);
        Assert.Equal("Doors at nine", plan.Entries[0].Note);
    }

    [Fact]
    public async Task InvalidArtistReturnsContractShapedValidationProblem()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/events")
        {
            Content = JsonContent.Create(ValidEvent() with { ArtistId = Guid.NewGuid() })
        };
        request.Headers.Add("X-Mock-Role", "admin");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Validation failed", problem.RootElement.GetProperty("title").GetString());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("artistId", out _));
    }

    private static SaveEventRequest ValidEvent() => new(
        "A Brand New Gig",
        DateTimeOffset.Parse("2026-10-02T10:00:00Z", CultureInfo.InvariantCulture),
        DateTimeOffset.Parse("2026-10-02T09:00:00Z", CultureInfo.InvariantCulture),
        "rock",
        "available",
        49,
        "https://images.example.test/gig.jpg",
        Guid.Parse("11111111-1111-4111-8111-111111111111"),
        Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"),
        "A sufficiently detailed description for this fictional event.",
        "https://example.com/tickets",
        "18+",
        false);
}
