using GigPlanner.Application.Artists;
using GigPlanner.Application.Events;
using GigPlanner.Application.Venues;
using GigPlanner.Domain.Catalogue;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Infrastructure.Persistence.Repositories;

internal sealed class ArtistRepository(GigPlannerDbContext db) : IArtistRepository
{
    public async Task<IReadOnlyList<Artist>> ListAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await db.Artists.AsNoTracking().Where(x => x.TenantId == tenantId).OrderBy(x => x.Name).ToListAsync(cancellationToken);

    public Task<Artist?> FindAsync(Guid tenantId, Guid artistId, CancellationToken cancellationToken) =>
        db.Artists.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == artistId, cancellationToken);

    public async Task<IReadOnlyList<GigEvent>?> ListEventsAsync(
        Guid tenantId,
        Guid artistId,
        CancellationToken cancellationToken)
    {
        if (!await db.Artists.AnyAsync(x => x.TenantId == tenantId && x.Id == artistId, cancellationToken)) return null;
        return await EventIncludes(db.Events.AsNoTracking())
            .Where(x => x.TenantId == tenantId && x.ArtistId == artistId)
            .OrderBy(x => x.StartsAt)
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<GigEvent> EventIncludes(IQueryable<GigEvent> query) =>
        query.Include(x => x.Artist).Include(x => x.Venue);
}

internal sealed class VenueRepository(GigPlannerDbContext db) : IVenueRepository
{
    public async Task<IReadOnlyList<Venue>> ListAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await db.Venues.AsNoTracking().Where(x => x.TenantId == tenantId).OrderBy(x => x.Name).ToListAsync(cancellationToken);

    public Task<Venue?> FindAsync(Guid tenantId, Guid venueId, CancellationToken cancellationToken) =>
        db.Venues.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == venueId, cancellationToken);

    public async Task<IReadOnlyList<GigEvent>?> ListEventsAsync(
        Guid tenantId,
        Guid venueId,
        CancellationToken cancellationToken)
    {
        if (!await db.Venues.AnyAsync(x => x.TenantId == tenantId && x.Id == venueId, cancellationToken)) return null;
        return await db.Events.AsNoTracking()
            .Include(x => x.Artist)
            .Include(x => x.Venue)
            .Where(x => x.TenantId == tenantId && x.VenueId == venueId)
            .OrderBy(x => x.StartsAt)
            .ToListAsync(cancellationToken);
    }
}

internal sealed class EventRepository(GigPlannerDbContext db) : IEventRepository
{
    public async Task<EventPage> ListAsync(
        Guid tenantId,
        ListEventsQuery request,
        CancellationToken cancellationToken)
    {
        var query = IncludeDirectory(db.Events.AsNoTracking()).Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
#pragma warning disable CA1304, CA1311, CA1862
            var term = request.Search.ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(term) || x.Artist.Name.ToLower().Contains(term));
#pragma warning restore CA1304, CA1311, CA1862
        }
        if (!string.IsNullOrWhiteSpace(request.Suburb)) query = query.Where(x => x.Venue.Suburb == request.Suburb);
        if (request.VenueId.HasValue) query = query.Where(x => x.VenueId == request.VenueId.Value);
        if (request.ArtistId.HasValue) query = query.Where(x => x.ArtistId == request.ArtistId.Value);
        if (!string.IsNullOrWhiteSpace(request.Genre)) query = query.Where(x => x.Genre == request.Genre);
        if (!string.IsNullOrWhiteSpace(request.Status)) query = query.Where(x => x.Status == request.Status);
        if (request.From.HasValue) query = query.Where(x => x.StartsAt >= request.From.Value.UtcDateTime);
        if (request.To.HasValue) query = query.Where(x => x.StartsAt <= request.To.Value.UtcDateTime);
        query = request.Sort switch
        {
            "date-desc" => query.OrderByDescending(x => x.StartsAt),
            "price-asc" => query.OrderBy(x => x.Price ?? 0),
            _ => query.OrderBy(x => x.StartsAt)
        };
        var totalItems = await query.CountAsync(cancellationToken);
        var items = await query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync(cancellationToken);
        return new EventPage(items, totalItems);
    }

    public Task<GigEvent?> FindAsync(
        Guid tenantId,
        Guid eventId,
        bool forUpdate,
        CancellationToken cancellationToken)
    {
        var query = IncludeDirectory(db.Events).Where(x => x.TenantId == tenantId);
        if (!forUpdate) query = query.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == eventId, cancellationToken);
    }

    public Task<Artist?> FindArtistAsync(Guid tenantId, Guid artistId, CancellationToken cancellationToken) =>
        db.Artists.Include(x => x.Tenant).SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == artistId, cancellationToken);

    public Task<Venue?> FindVenueAsync(Guid tenantId, Guid venueId, CancellationToken cancellationToken) =>
        db.Venues.Include(x => x.Tenant).SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == venueId, cancellationToken);

    public void Add(GigEvent item) => db.Events.Add(item);
    public void Remove(GigEvent item) => db.Events.Remove(item);

    private static IQueryable<GigEvent> IncludeDirectory(IQueryable<GigEvent> query) =>
        query.Include(x => x.Artist).Include(x => x.Venue);
}
