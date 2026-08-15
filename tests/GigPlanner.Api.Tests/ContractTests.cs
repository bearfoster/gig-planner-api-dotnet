using System.Net;
using System.Net.Http.Json;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using GigPlanner.Application.Artists;
using GigPlanner.Contracts.V1;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GigPlanner.Api.Tests;

public sealed class ContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory = factory;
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
    public async Task ArtistControllerPreservesTheExistingApiContract()
    {
        var artistId = Guid.Parse("11111111-1111-4111-8111-111111111111");

        var artists = await _client.GetFromJsonAsync<ArtistSummaryDto[]>("/api/v1/artists");
        var artist = await _client.GetFromJsonAsync<ArtistDto>($"/api/v1/artists/{artistId}");
        var events = await _client.GetFromJsonAsync<EventSummaryDto[]>($"/api/v1/artists/{artistId}/events");

        Assert.Equal(6, artists?.Length);
        Assert.Equal("Paul Kelly", artist?.Name);
        Assert.NotEmpty(events!);
        Assert.All(events!, item => Assert.Equal(artistId, item.Artist.Id));
    }

    [Fact]
    public async Task MissingArtistFromControllerReturnsProblemDetails()
    {
        var response = await _client.GetAsync($"/api/v1/artists/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Artist not found", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal("That artist could not be found.", problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnexpectedArtistServiceFailureReturnsCentralProblemDetails()
    {
        using var application = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IArtistService>();
                services.AddScoped<IArtistService, FailingArtistService>();
            }));
        using var client = application.CreateClient();

        var response = await client.GetAsync("/api/v1/artists");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Unexpected server error", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal(
            "An unexpected error occurred while processing the request.",
            problem.RootElement.GetProperty("detail").GetString());
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));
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
        const string traceId = "11111111111111111111111111111111";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/events")
        {
            Content = JsonContent.Create(ValidEvent() with { ArtistId = Guid.NewGuid() })
        };
        request.Headers.Add("X-Mock-Role", "admin");
        request.Headers.Add("traceparent", $"00-{traceId}-2222222222222222-01");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Validation failed", problem.RootElement.GetProperty("title").GetString());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("artistId", out _));
        Assert.Equal(traceId, problem.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task RuntimeOpenApiMatchesTheBackendOwnedSnapshotAndPreservesRoutes()
    {
        var runtime = JsonNode.Parse(await _client.GetStringAsync("/openapi/v1.json"));
        var snapshotPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "../../../../../openapi/gig-planner-v1.json"));
        var snapshot = JsonNode.Parse(await File.ReadAllTextAsync(
            snapshotPath,
            CancellationToken.None));

        runtime!.AsObject().Remove("servers");
        Assert.True(JsonNode.DeepEquals(snapshot, runtime));
        var paths = runtime["paths"]!.AsObject();
        Assert.Equal(
            [
                "/api/v1/artists", "/api/v1/artists/{artistId}", "/api/v1/artists/{artistId}/events",
                "/api/v1/events", "/api/v1/events/{eventId}", "/api/v1/me", "/api/v1/me/favourites",
                "/api/v1/me/favourites/{eventId}", "/api/v1/me/plans/{weekend}",
                "/api/v1/me/plans/{weekend}/events", "/api/v1/me/plans/{weekend}/events/{eventId}",
                "/api/v1/venues", "/api/v1/venues/{venueId}", "/api/v1/venues/{venueId}/events", "/health"
            ],
            paths.Select(item => item.Key).Order(StringComparer.Ordinal));
        Assert.DoesNotContain(paths.Select(item => item.Key), path => path.Contains("/tenants/", StringComparison.Ordinal));

        foreach (var (path, pathItem) in paths)
        {
            foreach (var operation in pathItem!.AsObject().Where(item =>
                         item.Key is "get" or "post" or "put" or "patch" or "delete"))
            {
                var responses = operation.Value!["responses"]!.AsObject();
                var success = responses.First(item => item.Key[0] == '2').Value!;
                if (success["content"] is null)
                {
                    Assert.Equal("delete", operation.Key);
                    continue;
                }

                Assert.True(
                    success["content"]!["application/json"]?["schema"] is not null,
                    $"{operation.Key.ToUpperInvariant()} {path} must describe its JSON success response.");
            }
        }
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

    private sealed class FailingArtistService : IArtistService
    {
        public Task<IReadOnlyList<ArtistSummaryDto>> ListArtistsAsync(CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Test-only service failure.");

        public Task<ArtistDto?> GetArtistAsync(Guid artistId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Test-only service failure.");

        public Task<IReadOnlyList<EventSummaryDto>?> ListArtistEventsAsync(
            Guid artistId,
            CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Test-only service failure.");
    }
}
