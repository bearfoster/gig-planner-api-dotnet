using GigPlanner.Api.Contracts;
using GigPlanner.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Api.Features;

public static class DirectoryEndpoints
{
    public static IEndpointRouteBuilder MapDirectoryEndpoints(this IEndpointRouteBuilder routes)
    {
        var artists = routes.MapGroup("/api/v1/artists").WithTags("Artists");
        artists.MapGet("/", ListArtists).WithName("ListArtists");
        artists.MapGet("/{artistId:guid}", GetArtist).WithName("GetArtist");
        artists.MapGet("/{artistId:guid}/events", ListArtistEvents).WithName("ListArtistEvents");

        var venues = routes.MapGroup("/api/v1/venues").WithTags("Venues");
        venues.MapGet("/", ListVenues).WithName("ListVenues");
        venues.MapGet("/{venueId:guid}", GetVenue).WithName("GetVenue");
        venues.MapGet("/{venueId:guid}/events", ListVenueEvents).WithName("ListVenueEvents");
        return routes;
    }

    private static async Task<IResult> ListArtists(GigPlannerDbContext db)
    {
        var items = await db.Artists.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
        return Results.Ok(items.Select(item => item.ToSummary()));
    }

    private static async Task<IResult> GetArtist(Guid artistId, GigPlannerDbContext db)
    {
        var item = await db.Artists.AsNoTracking().SingleOrDefaultAsync(item => item.Id == artistId);
        return item is null
            ? ApiResults.NotFound("Artist not found", "That artist could not be found.")
            : Results.Ok(item.ToDto());
    }

    private static async Task<IResult> ListArtistEvents(Guid artistId, GigPlannerDbContext db)
    {
        if (!await db.Artists.AnyAsync(item => item.Id == artistId))
            return ApiResults.NotFound("Artist not found", "That artist could not be found.");

        var events = await db.Events.AsNoTracking()
            .Include(item => item.Artist)
            .Include(item => item.Venue)
            .Where(item => item.ArtistId == artistId)
            .OrderBy(item => item.StartsAt)
            .ToListAsync();
        return Results.Ok(events.Select(item => item.ToSummary()));
    }

    private static async Task<IResult> ListVenues(GigPlannerDbContext db)
    {
        var items = await db.Venues.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
        return Results.Ok(items.Select(item => item.ToSummary()));
    }

    private static async Task<IResult> GetVenue(Guid venueId, GigPlannerDbContext db)
    {
        var item = await db.Venues.AsNoTracking().SingleOrDefaultAsync(item => item.Id == venueId);
        return item is null
            ? ApiResults.NotFound("Venue not found", "That venue could not be found.")
            : Results.Ok(item.ToDto());
    }

    private static async Task<IResult> ListVenueEvents(Guid venueId, GigPlannerDbContext db)
    {
        if (!await db.Venues.AnyAsync(item => item.Id == venueId))
            return ApiResults.NotFound("Venue not found", "That venue could not be found.");

        var events = await db.Events.AsNoTracking()
            .Include(item => item.Artist)
            .Include(item => item.Venue)
            .Where(item => item.VenueId == venueId)
            .OrderBy(item => item.StartsAt)
            .ToListAsync();
        return Results.Ok(events.Select(item => item.ToSummary()));
    }
}
