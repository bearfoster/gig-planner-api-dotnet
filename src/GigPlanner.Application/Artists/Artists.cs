using GigPlanner.Application.Common;
using GigPlanner.Contracts.V1;
using GigPlanner.Domain.Catalogue;

namespace GigPlanner.Application.Artists;

public interface IArtistRepository
{
    Task<IReadOnlyList<Artist>> ListAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<Artist?> FindAsync(Guid tenantId, Guid artistId, CancellationToken cancellationToken);
    Task<IReadOnlyList<GigEvent>?> ListEventsAsync(Guid tenantId, Guid artistId, CancellationToken cancellationToken);
}

public interface IArtistService
{
    Task<IReadOnlyList<ArtistSummaryDto>> ListArtistsAsync(CancellationToken cancellationToken);
    Task<ArtistDto?> GetArtistAsync(Guid artistId, CancellationToken cancellationToken);
    Task<IReadOnlyList<EventSummaryDto>?> ListArtistEventsAsync(Guid artistId, CancellationToken cancellationToken);
}

public sealed class ArtistService(IArtistRepository repository) : IArtistService
{
    public async Task<IReadOnlyList<ArtistSummaryDto>> ListArtistsAsync(CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("artists.list");
        var artists = await repository.ListAsync(CompatibilityData.SydneyTenantId, cancellationToken);
        return artists.Select(item => item.ToSummary()).ToArray();
    }

    public async Task<ArtistDto?> GetArtistAsync(Guid artistId, CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("artists.get");
        var artist = await repository.FindAsync(CompatibilityData.SydneyTenantId, artistId, cancellationToken);
        return artist?.ToDto();
    }

    public async Task<IReadOnlyList<EventSummaryDto>?> ListArtistEventsAsync(
        Guid artistId,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("artists.events.list");
        var events = await repository.ListEventsAsync(
            CompatibilityData.SydneyTenantId,
            artistId,
            cancellationToken);
        return events?.Select(item => item.ToSummary()).ToArray();
    }
}
