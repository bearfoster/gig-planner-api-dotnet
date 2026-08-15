using System.Diagnostics;
using GigPlanner.Application.Common;
using GigPlanner.Application.Events;
using GigPlanner.Contracts.V1;
using GigPlanner.Domain.Catalogue;
using GigPlanner.Domain.Tenancy;

namespace GigPlanner.Application.Tests;

public sealed class EventServiceTests
{
    [Fact]
    public async Task ListUsesTheExplicitCompatibilityTenantAndEmitsATrace()
    {
        var repository = new RecordingEventRepository();
        var service = new EventService(repository, new ImmediateUnitOfWork());
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == GigPlannerDiagnostics.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        var result = await service.ListAsync(
            new(null, null, null, null, null, null, null, null, 1, 9, "date-asc"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(CompatibilityData.SydneyTenantId, repository.LastTenantId);
        Assert.Equal("events.list", repository.ActivityNameObservedDuringCall);
    }

    [Fact]
    public async Task CreateRejectsAnArtistFromOutsideTheScopedTenant()
    {
        var repository = new RecordingEventRepository { ReturnArtist = false };
        var service = new EventService(repository, new ImmediateUnitOfWork());

        var result = await service.CreateAsync(ValidRequest(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorType.Validation, result.Error?.Type);
        Assert.Contains("artistId", result.Error!.Errors!.Keys);
        Assert.Equal(CompatibilityData.SydneyTenantId, repository.LastTenantId);
    }

    private static SaveEventRequest ValidRequest() => new(
        "Valid event",
        DateTimeOffset.Parse("2026-10-02T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
        DateTimeOffset.Parse("2026-10-02T09:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
        "rock",
        "available",
        20,
        "https://example.test/image.jpg",
        Guid.NewGuid(),
        Guid.NewGuid(),
        "A sufficiently detailed event description.",
        null,
        "18+");

    private sealed class RecordingEventRepository : IEventRepository
    {
        private readonly Tenant _tenant = new()
        {
            Id = CompatibilityData.SydneyTenantId,
            Name = "Sydney Gig Planner",
            TimeZoneId = "Australia/Sydney"
        };

        public Guid LastTenantId { get; private set; }
        public string? ActivityNameObservedDuringCall { get; private set; }
        public bool ReturnArtist { get; init; } = true;

        public Task<EventPage> ListAsync(Guid tenantId, ListEventsQuery query, CancellationToken cancellationToken)
        {
            LastTenantId = tenantId;
            ActivityNameObservedDuringCall = Activity.Current?.OperationName;
            return Task.FromResult(new EventPage([], 0));
        }

        public Task<GigEvent?> FindAsync(Guid tenantId, Guid eventId, bool forUpdate, CancellationToken cancellationToken) =>
            Task.FromResult<GigEvent?>(null);

        public Task<Artist?> FindArtistAsync(Guid tenantId, Guid artistId, CancellationToken cancellationToken)
        {
            LastTenantId = tenantId;
            return Task.FromResult(ReturnArtist ? Artist(artistId) : null);
        }

        public Task<Venue?> FindVenueAsync(Guid tenantId, Guid venueId, CancellationToken cancellationToken)
        {
            LastTenantId = tenantId;
            return Task.FromResult<Venue?>(new Venue
            {
                Id = venueId,
                TenantId = _tenant.Id,
                Tenant = _tenant,
                Name = "Venue",
                Suburb = "Sydney",
                Address = "Address",
                Capacity = 1,
                ImageUrl = "https://example.test/venue.jpg",
                Description = "Description"
            });
        }

        public void Add(GigEvent item) { }
        public void Remove(GigEvent item) { }

        private Artist Artist(Guid id) => new()
        {
            Id = id,
            TenantId = _tenant.Id,
            Tenant = _tenant,
            Name = "Artist",
            Genre = "rock",
            Hometown = "Sydney",
            ImageUrl = "https://example.test/artist.jpg",
            Bio = "Bio"
        };
    }

    private sealed class ImmediateUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => Task.FromResult(1);
        public Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken) =>
            operation(cancellationToken);
    }
}
