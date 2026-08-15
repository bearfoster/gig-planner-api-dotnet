using System.Security.Claims;
using GigPlanner.Api.Auth;
using GigPlanner.Application.Personal;
using GigPlanner.Contracts.V1;
using Microsoft.AspNetCore.Mvc;

namespace GigPlanner.Api.Features;

public static class MeEndpoints
{
    public static RouteGroupBuilder MapMeEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/me").WithTags("User").RequireAuthorization();
        group.MapGet("/", GetCurrentUser)
            .WithName("GetCurrentUser")
            .Produces<CurrentUserDto>()
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);
        group.MapGet("/favourites", ListFavourites)
            .WithName("ListFavourites")
            .Produces<IReadOnlyList<FavouriteDto>>()
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);
        group.MapPost("/favourites", AddFavourite)
            .WithName("AddFavourite")
            .Produces<FavouriteDto>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);
        group.MapDelete("/favourites/{eventId:guid}", RemoveFavourite)
            .WithName("RemoveFavourite")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
        group.MapGet("/plans/{weekend}", GetWeekendPlan)
            .WithName("GetWeekendPlan")
            .Produces<WeekendPlanDto>()
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);
        group.MapPost("/plans/{weekend}/events", AddWeekendPlanEntry)
            .WithName("AddWeekendPlanEntry")
            .Produces<WeekendPlanEntryDto>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);
        group.MapPatch("/plans/{weekend}/events/{eventId:guid}", UpdateWeekendPlanEntry)
            .WithName("UpdateWeekendPlanEntry")
            .Produces<WeekendPlanEntryDto>()
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
        group.MapDelete("/plans/{weekend}/events/{eventId:guid}", RemoveWeekendPlanEntry)
            .WithName("RemoveWeekendPlanEntry")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
        return group;
    }

    private static async Task<IResult> GetCurrentUser(
        ClaimsPrincipal principal,
        IPersonalService service,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var result = await service.GetCurrentUserAsync(actorId, principal.GetRoles(), cancellationToken);
        return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> ListFavourites(
        ClaimsPrincipal principal,
        IPersonalService service,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        return Results.Ok(await service.ListFavouritesAsync(actorId, cancellationToken));
    }

    private static async Task<IResult> AddFavourite(
        AddFavouriteRequest request,
        ClaimsPrincipal principal,
        IPersonalService service,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var result = await service.AddFavouriteAsync(actorId, request, cancellationToken);
        return result.IsSuccess
            ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
            : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> RemoveFavourite(
        Guid eventId,
        ClaimsPrincipal principal,
        IPersonalService service,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var result = await service.RemoveFavouriteAsync(actorId, eventId, cancellationToken);
        return result.IsSuccess ? Results.NoContent() : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> GetWeekendPlan(
        DateOnly weekend,
        ClaimsPrincipal principal,
        IPersonalService service,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        return Results.Ok(await service.GetWeekendPlanAsync(actorId, weekend, cancellationToken));
    }

    private static async Task<IResult> AddWeekendPlanEntry(
        DateOnly weekend,
        AddWeekendPlanEntryRequest request,
        ClaimsPrincipal principal,
        IPersonalService service,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var result = await service.AddWeekendPlanEntryAsync(actorId, weekend, request, cancellationToken);
        return result.IsSuccess
            ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
            : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> UpdateWeekendPlanEntry(
        DateOnly weekend,
        Guid eventId,
        UpdateWeekendPlanEntryRequest request,
        ClaimsPrincipal principal,
        IPersonalService service,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var result = await service.UpdateWeekendPlanEntryAsync(actorId, weekend, eventId, request, cancellationToken);
        return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.FromError(result.Error!);
    }

    private static async Task<IResult> RemoveWeekendPlanEntry(
        DateOnly weekend,
        Guid eventId,
        ClaimsPrincipal principal,
        IPersonalService service,
        CancellationToken cancellationToken)
    {
        if (!principal.TryGetActorId(out var actorId)) return InvalidActor();
        var result = await service.RemoveWeekendPlanEntryAsync(actorId, weekend, eventId, cancellationToken);
        return result.IsSuccess ? Results.NoContent() : ApiResults.FromError(result.Error!);
    }

    private static IResult InvalidActor() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Authentication required",
        detail: "The access token must contain a GUID subject identifier.");
}
