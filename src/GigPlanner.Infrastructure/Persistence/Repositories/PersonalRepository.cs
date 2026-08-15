using GigPlanner.Application.Personal;
using GigPlanner.Domain.Catalogue;
using GigPlanner.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Infrastructure.Persistence.Repositories;

internal sealed class PersonalRepository(GigPlannerDbContext db) : IPersonalRepository
{
    public Task<AppUser?> FindUserAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

    public async Task<IReadOnlyList<Favourite>> ListFavouritesAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken) =>
        await db.Favourites.AsNoTracking()
            .Include(x => x.Event).ThenInclude(x => x.Artist)
            .Include(x => x.Event).ThenInclude(x => x.Venue)
            .Where(x => x.TenantId == tenantId && x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<GigEvent?> FindEventAsync(Guid tenantId, Guid eventId, CancellationToken cancellationToken) =>
        db.Events.Include(x => x.Tenant).Include(x => x.Artist).Include(x => x.Venue)
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == eventId, cancellationToken);

    public Task<Favourite?> FindFavouriteAsync(
        Guid tenantId,
        Guid userId,
        Guid eventId,
        CancellationToken cancellationToken) =>
        db.Favourites.SingleOrDefaultAsync(
            x => x.TenantId == tenantId && x.UserId == userId && x.EventId == eventId,
            cancellationToken);

    public void AddFavourite(Favourite favourite) => db.Favourites.Add(favourite);
    public void RemoveFavourite(Favourite favourite) => db.Favourites.Remove(favourite);

    public async Task<IReadOnlyList<WeekendPlanEntry>> ListPlanAsync(
        Guid tenantId,
        Guid userId,
        DateOnly weekend,
        CancellationToken cancellationToken) =>
        await PlanQuery(false)
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Weekend == weekend)
            .OrderBy(x => x.Event.StartsAt)
            .ToListAsync(cancellationToken);

    public Task<WeekendPlanEntry?> FindPlanEntryAsync(
        Guid tenantId,
        Guid userId,
        DateOnly weekend,
        Guid eventId,
        CancellationToken cancellationToken) =>
        PlanQuery(true).SingleOrDefaultAsync(
            x => x.TenantId == tenantId && x.UserId == userId && x.Weekend == weekend && x.EventId == eventId,
            cancellationToken);

    public void AddPlanEntry(WeekendPlanEntry entry) => db.WeekendPlanEntries.Add(entry);
    public void RemovePlanEntry(WeekendPlanEntry entry) => db.WeekendPlanEntries.Remove(entry);

    private IQueryable<WeekendPlanEntry> PlanQuery(bool tracking)
    {
        var query = db.WeekendPlanEntries
            .Include(x => x.Event).ThenInclude(x => x.Artist)
            .Include(x => x.Event).ThenInclude(x => x.Venue);
        return tracking ? query : query.AsNoTracking();
    }
}
