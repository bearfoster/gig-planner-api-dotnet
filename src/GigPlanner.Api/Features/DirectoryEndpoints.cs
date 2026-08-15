using GigPlanner.Application.Venues;

namespace GigPlanner.Api.Features;

public static class DirectoryEndpoints
{
    public static IEndpointRouteBuilder MapDirectoryEndpoints(this IEndpointRouteBuilder routes)
    {
        var venues = routes.MapGroup("/api/v1/venues").WithTags("Venues");
        venues.MapGet("/", ListVenues).WithName("ListVenues");
        venues.MapGet("/{venueId:guid}", GetVenue).WithName("GetVenue");
        venues.MapGet("/{venueId:guid}/events", ListVenueEvents).WithName("ListVenueEvents");
        return routes;
    }

    private static async Task<IResult> ListVenues(IVenueService service, CancellationToken cancellationToken) =>
        Results.Ok(await service.ListVenuesAsync(cancellationToken));

    private static async Task<IResult> GetVenue(
        Guid venueId,
        IVenueService service,
        CancellationToken cancellationToken)
    {
        var item = await service.GetVenueAsync(venueId, cancellationToken);
        return item is null
            ? ApiResults.NotFound("Venue not found", "That venue could not be found.")
            : Results.Ok(item);
    }

    private static async Task<IResult> ListVenueEvents(
        Guid venueId,
        IVenueService service,
        CancellationToken cancellationToken)
    {
        var events = await service.ListVenueEventsAsync(venueId, cancellationToken);
        return events is null
            ? ApiResults.NotFound("Venue not found", "That venue could not be found.")
            : Results.Ok(events);
    }
}
