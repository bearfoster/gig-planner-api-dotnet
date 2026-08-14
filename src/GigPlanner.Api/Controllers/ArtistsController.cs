using GigPlanner.Api.Contracts;
using GigPlanner.Api.Features.Artists;
using Microsoft.AspNetCore.Mvc;

namespace GigPlanner.Api.Controllers;

[ApiController]
[Route("api/v1/artists")]
public sealed class ArtistsController(IArtistService artistService) : ControllerBase
{
    [HttpGet(Name = "ListArtists")]
    public async Task<ActionResult<IReadOnlyList<ArtistSummaryDto>>> ListArtists(
        CancellationToken cancellationToken)
    {
        var artists = await artistService.ListArtistsAsync(cancellationToken);
        return Ok(artists);
    }

    [HttpGet("{artistId:guid}", Name = "GetArtist")]
    public async Task<ActionResult<ArtistDto>> GetArtist(
        Guid artistId,
        CancellationToken cancellationToken)
    {
        var artist = await artistService.GetArtistAsync(artistId, cancellationToken);

        return artist is null
            ? ArtistNotFound()
            : Ok(artist);
    }

    [HttpGet("{artistId:guid}/events", Name = "ListArtistEvents")]
    public async Task<ActionResult<IReadOnlyList<EventSummaryDto>>> ListArtistEvents(
        Guid artistId,
        CancellationToken cancellationToken)
    {
        var events = await artistService.ListArtistEventsAsync(artistId, cancellationToken);

        return events is null
            ? ArtistNotFound()
            : Ok(events);
    }

    private ObjectResult ArtistNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Artist not found",
        detail: "That artist could not be found.");
}
