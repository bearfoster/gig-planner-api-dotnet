using GigPlanner.Api.Contracts;
using GigPlanner.Api.Controllers;
using GigPlanner.Api.Features.Artists;

namespace GigPlanner.Api.Tests;

public sealed class ArtistsControllerTests
{
    [Fact]
    public async Task ActionsPassRequestCancellationToTheArtistService()
    {
        var service = new RecordingArtistService();
        var controller = new ArtistsController(service);
        using var cancellation = new CancellationTokenSource();
        var artistId = Guid.NewGuid();

        await controller.ListArtists(cancellation.Token);
        await controller.GetArtist(artistId, cancellation.Token);
        await controller.ListArtistEvents(artistId, cancellation.Token);

        Assert.Equal([cancellation.Token, cancellation.Token, cancellation.Token], service.ObservedTokens);
    }

    private sealed class RecordingArtistService : IArtistService
    {
        public List<CancellationToken> ObservedTokens { get; } = [];

        public Task<IReadOnlyList<ArtistSummaryDto>> ListArtistsAsync(CancellationToken cancellationToken)
        {
            ObservedTokens.Add(cancellationToken);
            return Task.FromResult<IReadOnlyList<ArtistSummaryDto>>([]);
        }

        public Task<ArtistDto?> GetArtistAsync(Guid artistId, CancellationToken cancellationToken)
        {
            ObservedTokens.Add(cancellationToken);
            return Task.FromResult<ArtistDto?>(null);
        }

        public Task<IReadOnlyList<EventSummaryDto>?> ListArtistEventsAsync(
            Guid artistId,
            CancellationToken cancellationToken)
        {
            ObservedTokens.Add(cancellationToken);
            return Task.FromResult<IReadOnlyList<EventSummaryDto>?>([]);
        }
    }
}
