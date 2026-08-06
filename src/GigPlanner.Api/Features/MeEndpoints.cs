using System.Security.Claims;
using GigPlanner.Api.Auth;
using GigPlanner.Api.Contracts;
using GigPlanner.Api.Domain;
using GigPlanner.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Api.Features;

public static class MeEndpoints
{
    public static RouteGroupBuilder MapMeEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/me").WithTags("User").RequireAuthorization();
        group.MapGet("/", GetCurrentUser).WithName("GetCurrentUser");
        group.MapGet("/favourites", ListFavourites).WithName("ListFavourites");
        group.MapPost("/favourites", AddFavourite).WithName("AddFavourite");
        group.MapDelete("/favourites/{eventId:guid}", RemoveFavourite).WithName("RemoveFavourite");
        group.MapGet("/plans/{weekend}", GetWeekendPlan).WithName("GetWeekendPlan");
        group.MapPost("/plans/{weekend}/events", AddWeekendPlanEntry).WithName("AddWeekendPlanEntry");
        group.MapPatch("/plans/{weekend}/events/{eventId:guid}", UpdateWeekendPlanEntry).WithName("UpdateWeekendPlanEntry");
        group.MapDelete("/plans/{weekend}/events/{eventId:guid}", RemoveWeekendPlanEntry).WithName("RemoveWeekendPlanEntry");
        return group;
    }

    private static async Task<IResult> GetCurrentUser(ClaimsPrincipal principal, GigPlannerDbContext db)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(item => item.Id == actorId);
        if (user is null) return UnknownActor();
        return Results.Ok(new CurrentUserDto(
            user.Id, user.Name, user.Email, user.AvatarUrl, user.Initials, principal.GetRoles()));
    }

    private static async Task<IResult> ListFavourites(ClaimsPrincipal principal, GigPlannerDbContext db)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var items = await db.Favourites.AsNoTracking()
            .Include(item => item.Event).ThenInclude(item => item.Artist)
            .Include(item => item.Event).ThenInclude(item => item.Venue)
            .Where(item => item.UserId == actorId)
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync();
        return Results.Ok(items.Select(item => item.ToDto()));
    }

    private static async Task<IResult> AddFavourite(
        AddFavouriteRequest request,
        ClaimsPrincipal principal,
        GigPlannerDbContext db)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var item = await db.Events.Include(item => item.Artist).Include(item => item.Venue)
            .SingleOrDefaultAsync(item => item.Id == request.EventId);
        if (item is null) return ApiResults.NotFound("Event not found", "The event no longer exists.");

        var favourite = await db.Favourites.SingleOrDefaultAsync(
            existing => existing.UserId == actorId && existing.EventId == request.EventId);
        if (favourite is null)
        {
            favourite = new Favourite
            {
                UserId = actorId,
                User = null!,
                EventId = item.Id,
                Event = item,
                CreatedAt = DateTime.UtcNow
            };
            db.Favourites.Add(favourite);
        }
        else
        {
            favourite.CreatedAt = DateTime.UtcNow;
            favourite.Event = item;
        }

        await db.SaveChangesAsync();
        return Results.Json(favourite.ToDto(), statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> RemoveFavourite(Guid eventId, ClaimsPrincipal principal, GigPlannerDbContext db)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var favourite = await db.Favourites.SingleOrDefaultAsync(
            item => item.UserId == actorId && item.EventId == eventId);
        if (favourite is null)
            return ApiResults.NotFound("Favourite not found", "The event is not in your favourites.");

        db.Favourites.Remove(favourite);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> GetWeekendPlan(DateOnly weekend, ClaimsPrincipal principal, GigPlannerDbContext db)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var entries = await PlanQuery(db)
            .Where(item => item.UserId == actorId && item.Weekend == weekend)
            .OrderBy(item => item.Event.StartsAt)
            .ToListAsync();
        return Results.Ok(new WeekendPlanDto(weekend, entries.Select(item => item.ToDto()).ToArray()));
    }

    private static async Task<IResult> AddWeekendPlanEntry(
        DateOnly weekend,
        AddWeekendPlanEntryRequest request,
        ClaimsPrincipal principal,
        GigPlannerDbContext db)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var note = request.Note ?? "";
        if (note.Length > 500) return ApiResults.Validation(new Dictionary<string, string[]> { ["note"] = ["Note cannot exceed 500 characters."] });

        var item = await db.Events.Include(item => item.Artist).Include(item => item.Venue)
            .SingleOrDefaultAsync(item => item.Id == request.EventId);
        if (item is null) return ApiResults.NotFound("Event not found", "The event no longer exists.");

        var entry = await db.WeekendPlanEntries.SingleOrDefaultAsync(existing =>
            existing.UserId == actorId && existing.Weekend == weekend && existing.EventId == request.EventId);
        if (entry is null)
        {
            entry = new WeekendPlanEntry
            {
                UserId = actorId,
                User = null!,
                Weekend = weekend,
                EventId = item.Id,
                Event = item,
                Note = note
            };
            db.WeekendPlanEntries.Add(entry);
        }
        else
        {
            entry.Note = note;
            entry.Event = item;
        }

        await db.SaveChangesAsync();
        return Results.Json(entry.ToDto(), statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> UpdateWeekendPlanEntry(
        DateOnly weekend,
        Guid eventId,
        UpdateWeekendPlanEntryRequest request,
        ClaimsPrincipal principal,
        GigPlannerDbContext db)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        if (request.Note.Length > 500) return ApiResults.Validation(new Dictionary<string, string[]> { ["note"] = ["Note cannot exceed 500 characters."] });

        var entry = await PlanQuery(db, tracking: true).SingleOrDefaultAsync(item =>
            item.UserId == actorId && item.Weekend == weekend && item.EventId == eventId);
        if (entry is null) return ApiResults.NotFound("Plan entry not found", "That event is not in this plan.");

        entry.Note = request.Note;
        await db.SaveChangesAsync();
        return Results.Ok(entry.ToDto());
    }

    private static async Task<IResult> RemoveWeekendPlanEntry(
        DateOnly weekend,
        Guid eventId,
        ClaimsPrincipal principal,
        GigPlannerDbContext db)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var entry = await db.WeekendPlanEntries.SingleOrDefaultAsync(item =>
            item.UserId == actorId && item.Weekend == weekend && item.EventId == eventId);
        if (entry is null) return ApiResults.NotFound("Plan entry not found", "That event is not in this plan.");

        db.WeekendPlanEntries.Remove(entry);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static IQueryable<WeekendPlanEntry> PlanQuery(GigPlannerDbContext db, bool tracking = false)
    {
        var query = db.WeekendPlanEntries
            .Include(item => item.Event).ThenInclude(item => item.Artist)
            .Include(item => item.Event).ThenInclude(item => item.Venue);
        return tracking ? query : query.AsNoTracking();
    }

    private static IResult InvalidActor() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Authentication required",
        detail: "The access token must contain a GUID subject identifier.");

    private static IResult UnknownActor() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Unknown user",
        detail: "The authenticated user has not been provisioned in Gig Planner.");
}
