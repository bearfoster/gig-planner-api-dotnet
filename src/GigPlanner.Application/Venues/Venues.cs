using GigPlanner.Application.Common;
using GigPlanner.Contracts.V1;
using GigPlanner.Domain.Catalogue;

namespace GigPlanner.Application.Venues;

public interface IVenueRepository
{
    Task<IReadOnlyList<Venue>> ListAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<Venue?> FindAsync(Guid tenantId, Guid venueId, CancellationToken cancellationToken);
    Task<IReadOnlyList<GigEvent>?> ListEventsAsync(Guid tenantId, Guid venueId, CancellationToken cancellationToken);
}

public interface IVenueService
{
    Task<IReadOnlyList<VenueSummaryDto>> ListVenuesAsync(CancellationToken cancellationToken);
    Task<VenueDto?> GetVenueAsync(Guid venueId, CancellationToken cancellationToken);
    Task<IReadOnlyList<EventSummaryDto>?> ListVenueEventsAsync(Guid venueId, CancellationToken cancellationToken);
}

public sealed class VenueService(IVenueRepository repository) : IVenueService
{
    public async Task<IReadOnlyList<VenueSummaryDto>> ListVenuesAsync(CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("venues.list");
        var venues = await repository.ListAsync(CompatibilityData.SydneyTenantId, cancellationToken);
        return venues.Select(item => item.ToSummary()).ToArray();
    }

    public async Task<VenueDto?> GetVenueAsync(Guid venueId, CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("venues.get");
        var venue = await repository.FindAsync(CompatibilityData.SydneyTenantId, venueId, cancellationToken);
        return venue?.ToDto();
    }

    public async Task<IReadOnlyList<EventSummaryDto>?> ListVenueEventsAsync(Guid venueId, CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("venues.events.list");
        var events = await repository.ListEventsAsync(CompatibilityData.SydneyTenantId, venueId, cancellationToken);
        return events?.Select(item => item.ToSummary()).ToArray();
    }
}
