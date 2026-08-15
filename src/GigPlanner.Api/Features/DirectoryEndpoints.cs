using GigPlanner.Application.Venues;
using GigPlanner.Contracts.V1;
using Microsoft.AspNetCore.Mvc;

namespace GigPlanner.Api.Features;

public static class DirectoryEndpoints
{
    public static IEndpointRouteBuilder MapDirectoryEndpoints(this IEndpointRouteBuilder routes)
    {
        var venues = routes.MapGroup("/api/v1/venues").WithTags("Venues");
        venues.MapGet("/", ListVenues)
            .WithName("ListVenues")
            .Produces<IReadOnlyList<VenueSummaryDto>>();
        venues.MapGet("/{venueId:guid}", GetVenue)
            .WithName("GetVenue")
            .Produces<VenueDto>()
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
        venues.MapGet("/{venueId:guid}/events", ListVenueEvents)
            .WithName("ListVenueEvents")
            .Produces<IReadOnlyList<EventSummaryDto>>()
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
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
