using GigPlanner.Api.Contracts;
using GigPlanner.Api.Domain;
using GigPlanner.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Api.Features;

public static class EventEndpoints
{
    private static readonly HashSet<string> Genres =
        new(["rock", "indie", "folk", "electronic", "jazz", "punk", "pop", "country"], StringComparer.Ordinal);

    private static readonly HashSet<string> Statuses =
        new(["available", "limited", "sold-out", "cancelled"], StringComparer.Ordinal);

    public static RouteGroupBuilder MapEventEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/events").WithTags("Events");

        group.MapGet("/", ListEvents).WithName("ListEvents");
        group.MapGet("/{eventId:guid}", GetEvent).WithName("GetEvent");
        group.MapPost("/", CreateEvent).RequireAuthorization(policy => policy.RequireRole("admin")).WithName("CreateEvent");
        group.MapPut("/{eventId:guid}", UpdateEvent).RequireAuthorization(policy => policy.RequireRole("admin")).WithName("UpdateEvent");
        group.MapDelete("/{eventId:guid}", DeleteEvent).RequireAuthorization(policy => policy.RequireRole("admin")).WithName("DeleteEvent");

        return group;
    }

    private static async Task<IResult> ListEvents(
        GigPlannerDbContext db,
        string? search,
        string? suburb,
        Guid? venueId,
        Guid? artistId,
        string? genre,
        string? status,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page = 1,
        int pageSize = 9,
        string sort = "date-asc")
    {
        if (search?.Length > 100)
        {
            return ApiResults.BadRequest("Invalid request", "Search cannot exceed 100 characters.");
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var query = db.Events.AsNoTracking().Include(item => item.Artist).Include(item => item.Venue).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
#pragma warning disable CA1304, CA1311, CA1862 // These string operations must remain EF-translatable.
            var term = search.ToLower();
            query = query.Where(item => item.Name.ToLower().Contains(term) || item.Artist.Name.ToLower().Contains(term));
#pragma warning restore CA1304, CA1311, CA1862
        }
        if (!string.IsNullOrWhiteSpace(suburb)) query = query.Where(item => item.Venue.Suburb == suburb);
        if (venueId.HasValue) query = query.Where(item => item.VenueId == venueId.Value);
        if (artistId.HasValue) query = query.Where(item => item.ArtistId == artistId.Value);
        if (!string.IsNullOrWhiteSpace(genre)) query = query.Where(item => item.Genre == genre);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(item => item.Status == status);
        if (from.HasValue) query = query.Where(item => item.StartsAt >= from.Value.UtcDateTime);
        if (to.HasValue) query = query.Where(item => item.StartsAt <= to.Value.UtcDateTime);

        query = sort switch
        {
            "date-desc" => query.OrderByDescending(item => item.StartsAt),
            "price-asc" => query.OrderBy(item => item.Price ?? 0),
            _ => query.OrderBy(item => item.StartsAt)
        };

        var totalItems = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        var response = new PagedEventsDto(
            items.Select(item => item.ToSummary()).ToArray(),
            page,
            pageSize,
            totalItems,
            (int)Math.Ceiling(totalItems / (double)pageSize));
        return Results.Ok(response);
    }

    private static async Task<IResult> GetEvent(Guid eventId, GigPlannerDbContext db)
    {
        var item = await EventQuery(db).SingleOrDefaultAsync(item => item.Id == eventId);
        return item is null
            ? ApiResults.NotFound("Event not found", "That gig may have been removed or the link is incorrect.")
            : Results.Ok(item.ToDto());
    }

    private static async Task<IResult> CreateEvent(SaveEventRequest request, GigPlannerDbContext db)
    {
        var validation = await ValidateAsync(request, db);
        if (validation.Errors.Count > 0) return ApiResults.Validation(validation.Errors);

        var item = BuildEvent(Guid.NewGuid(), request, validation.Artist!, validation.Venue!);
        db.Events.Add(item);
        await db.SaveChangesAsync();
        return Results.Created($"/api/v1/events/{item.Id}", item.ToDto());
    }

    private static async Task<IResult> UpdateEvent(Guid eventId, SaveEventRequest request, GigPlannerDbContext db)
    {
        var item = await EventQuery(db, tracking: true).SingleOrDefaultAsync(item => item.Id == eventId);
        if (item is null) return ApiResults.NotFound("Event not found", "The event no longer exists.");

        var validation = await ValidateAsync(request, db);
        if (validation.Errors.Count > 0) return ApiResults.Validation(validation.Errors);

        ApplyEvent(item, request, validation.Artist!, validation.Venue!);
        await db.SaveChangesAsync();
        return Results.Ok(item.ToDto());
    }

    private static async Task<IResult> DeleteEvent(Guid eventId, GigPlannerDbContext db)
    {
        var item = await db.Events.SingleOrDefaultAsync(item => item.Id == eventId);
        if (item is null) return ApiResults.NotFound("Event not found", "The event no longer exists.");

        db.Events.Remove(item);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static IQueryable<GigEvent> EventQuery(GigPlannerDbContext db, bool tracking = false)
    {
        var query = db.Events.Include(item => item.Artist).Include(item => item.Venue);
        return tracking ? query : query.AsNoTracking();
    }

    private static async Task<(Dictionary<string, string[]> Errors, Artist? Artist, Venue? Venue)> ValidateAsync(
        SaveEventRequest request,
        GigPlannerDbContext db)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length < 3)
            errors["name"] = ["Name must contain at least 3 characters."];
        else if (request.Name.Length > 120)
            errors["name"] = ["Name cannot exceed 120 characters."];
        else if (request.Name.Contains("reject", StringComparison.OrdinalIgnoreCase))
            errors["name"] = ["The API rejected this event name."];
        if (!Genres.Contains(request.Genre)) errors["genre"] = ["Choose a valid genre."];
        if (!Statuses.Contains(request.Status)) errors["status"] = ["Choose a valid status."];
        if (request.Price < 0) errors["price"] = ["Price cannot be negative."];
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Length < 20)
            errors["description"] = ["Description must contain at least 20 characters."];
        if (!Uri.TryCreate(request.ImageUrl, UriKind.Absolute, out _)) errors["imageUrl"] = ["Choose a valid image URL."];
        if (request.TicketUrl is not null && !Uri.TryCreate(request.TicketUrl, UriKind.Absolute, out _))
            errors["ticketUrl"] = ["Choose a valid ticket URL."];

        var artist = await db.Artists.FindAsync(request.ArtistId);
        var venue = await db.Venues.FindAsync(request.VenueId);
        if (artist is null) errors["artistId"] = ["Choose a valid artist."];
        if (venue is null) errors["venueId"] = ["Choose a valid venue."];
        return (errors, artist, venue);
    }

    private static GigEvent BuildEvent(Guid id, SaveEventRequest request, Artist artist, Venue venue)
    {
        var item = new GigEvent
        {
            Id = id,
            Name = request.Name,
            StartsAt = request.StartsAt.UtcDateTime,
            DoorsAt = request.DoorsAt.UtcDateTime,
            Genre = request.Genre,
            Status = request.Status,
            Price = request.Price,
            ImageUrl = request.ImageUrl,
            ArtistId = artist.Id,
            Artist = artist,
            VenueId = venue.Id,
            Venue = venue,
            Description = request.Description,
            TicketUrl = request.TicketUrl,
            AgeRestriction = request.AgeRestriction,
            Featured = request.Featured
        };
        return item;
    }

    private static void ApplyEvent(GigEvent item, SaveEventRequest request, Artist artist, Venue venue)
    {
        item.Name = request.Name;
        item.StartsAt = request.StartsAt.UtcDateTime;
        item.DoorsAt = request.DoorsAt.UtcDateTime;
        item.Genre = request.Genre;
        item.Status = request.Status;
        item.Price = request.Price;
        item.ImageUrl = request.ImageUrl;
        item.ArtistId = artist.Id;
        item.Artist = artist;
        item.VenueId = venue.Id;
        item.Venue = venue;
        item.Description = request.Description;
        item.TicketUrl = request.TicketUrl;
        item.AgeRestriction = request.AgeRestriction;
        item.Featured = request.Featured;
    }
}
