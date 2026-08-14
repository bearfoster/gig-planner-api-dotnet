using GigPlanner.Api.Contracts;
using GigPlanner.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Api.Features.Artists;

public sealed class ArtistService(GigPlannerDbContext db) : IArtistService
{
    public async Task<IReadOnlyList<ArtistSummaryDto>> ListArtistsAsync(CancellationToken cancellationToken)
    {
        return await db.Artists
            .AsNoTracking()
            .OrderBy(artist => artist.Name)
            .Select(artist => artist.ToSummary())
            .ToListAsync(cancellationToken);
    }

    public async Task<ArtistDto?> GetArtistAsync(Guid artistId, CancellationToken cancellationToken)
    {
        var artist = await db.Artists
            .AsNoTracking()
            .SingleOrDefaultAsync(artist => artist.Id == artistId, cancellationToken);

        return artist?.ToDto();
    }

    public async Task<IReadOnlyList<EventSummaryDto>?> ListArtistEventsAsync(
        Guid artistId,
        CancellationToken cancellationToken)
    {
        if (!await db.Artists.AnyAsync(artist => artist.Id == artistId, cancellationToken))
        {
            return null;
        }

        var events = await db.Events
            .AsNoTracking()
            .Include(item => item.Artist)
            .Include(item => item.Venue)
            .Where(item => item.ArtistId == artistId)
            .OrderBy(item => item.StartsAt)
            .ToListAsync(cancellationToken);

        return events.Select(item => item.ToSummary()).ToArray();
    }
}
