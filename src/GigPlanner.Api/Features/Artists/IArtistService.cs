using GigPlanner.Api.Contracts;

namespace GigPlanner.Api.Features.Artists;

public interface IArtistService
{
    Task<IReadOnlyList<ArtistSummaryDto>> ListArtistsAsync(CancellationToken cancellationToken);

    Task<ArtistDto?> GetArtistAsync(Guid artistId, CancellationToken cancellationToken);

    Task<IReadOnlyList<EventSummaryDto>?> ListArtistEventsAsync(
        Guid artistId,
        CancellationToken cancellationToken);
}
