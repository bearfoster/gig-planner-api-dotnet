using GigPlanner.Application.Events;
using GigPlanner.Contracts.V1;

namespace GigPlanner.Api.Features;

public static class EventEndpoints
{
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
        IEventService service,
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
        string sort = "date-asc",
        CancellationToken cancellationToken = default)
    {
        var result = await service.ListAsync(
            new(search, suburb, venueId, artistId, genre, status, from, to, page, pageSize, sort),
            cancellationToken);
        return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> GetEvent(
        Guid eventId,
        IEventService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(eventId, cancellationToken);
        return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> CreateEvent(
        SaveEventRequest request,
        IEventService service,
        CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);
        return result.IsSuccess
            ? Results.Created($"/api/v1/events/{result.Value!.Id}", result.Value)
            : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> UpdateEvent(
        Guid eventId,
        SaveEventRequest request,
        IEventService service,
        CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(eventId, request, cancellationToken);
        return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> DeleteEvent(
        Guid eventId,
        IEventService service,
        CancellationToken cancellationToken)
    {
        var result = await service.DeleteAsync(eventId, cancellationToken);
        return result.IsSuccess ? Results.NoContent() : ApiResults.FromError(result.Error!);
    }
}
