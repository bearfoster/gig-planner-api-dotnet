using GigPlanner.Application.Common;
using GigPlanner.Contracts.V1;
using GigPlanner.Domain.Catalogue;

namespace GigPlanner.Application.Events;

public sealed record ListEventsQuery(
    string? Search,
    string? Suburb,
    Guid? VenueId,
    Guid? ArtistId,
    string? Genre,
    string? Status,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Page,
    int PageSize,
    string Sort);

public sealed record EventPage(IReadOnlyList<GigEvent> Items, int TotalItems);

public interface IEventRepository
{
    Task<EventPage> ListAsync(Guid tenantId, ListEventsQuery query, CancellationToken cancellationToken);
    Task<GigEvent?> FindAsync(Guid tenantId, Guid eventId, bool forUpdate, CancellationToken cancellationToken);
    Task<Artist?> FindArtistAsync(Guid tenantId, Guid artistId, CancellationToken cancellationToken);
    Task<Venue?> FindVenueAsync(Guid tenantId, Guid venueId, CancellationToken cancellationToken);
    void Add(GigEvent item);
    void Remove(GigEvent item);
}

public interface IEventService
{
    Task<ApplicationResult<PagedEventsDto>> ListAsync(ListEventsQuery query, CancellationToken cancellationToken);
    Task<ApplicationResult<EventDto>> GetAsync(Guid eventId, CancellationToken cancellationToken);
    Task<ApplicationResult<EventDto>> CreateAsync(SaveEventRequest request, CancellationToken cancellationToken);
    Task<ApplicationResult<EventDto>> UpdateAsync(Guid eventId, SaveEventRequest request, CancellationToken cancellationToken);
    Task<ApplicationResult<bool>> DeleteAsync(Guid eventId, CancellationToken cancellationToken);
}

public sealed class EventService(IEventRepository repository, IUnitOfWork unitOfWork) : IEventService
{
    private static readonly HashSet<string> Genres =
        new(["rock", "indie", "folk", "electronic", "jazz", "punk", "pop", "country"], StringComparer.Ordinal);

    private static readonly HashSet<string> Statuses =
        new(["available", "limited", "sold-out", "cancelled"], StringComparer.Ordinal);

    public async Task<ApplicationResult<PagedEventsDto>> ListAsync(
        ListEventsQuery query,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("events.list");
        if (query.Search?.Length > 100)
        {
            return ApplicationResult<PagedEventsDto>.Failure(new(
                ApplicationErrorType.BadRequest,
                "Invalid request",
                "Search cannot exceed 100 characters."));
        }

        var normalized = query with
        {
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, 50)
        };
        var page = await repository.ListAsync(CompatibilityData.SydneyTenantId, normalized, cancellationToken);
        return ApplicationResult<PagedEventsDto>.Success(new(
            page.Items.Select(item => item.ToSummary()).ToArray(),
            normalized.Page,
            normalized.PageSize,
            page.TotalItems,
            (int)Math.Ceiling(page.TotalItems / (double)normalized.PageSize)));
    }

    public async Task<ApplicationResult<EventDto>> GetAsync(Guid eventId, CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("events.get");
        var item = await repository.FindAsync(CompatibilityData.SydneyTenantId, eventId, false, cancellationToken);
        return item is null
            ? NotFound("That gig may have been removed or the link is incorrect.")
            : ApplicationResult<EventDto>.Success(item.ToDto());
    }

    public async Task<ApplicationResult<EventDto>> CreateAsync(
        SaveEventRequest request,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("events.create");
        return await unitOfWork.ExecuteAsync(async transactionCancellationToken =>
        {
            var validation = await ValidateAsync(request, transactionCancellationToken);
            if (validation.Error is not null)
            {
                return ApplicationResult<EventDto>.Failure(validation.Error);
            }

            var item = BuildEvent(Guid.NewGuid(), request, validation.Artist!, validation.Venue!);
            repository.Add(item);
            await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ApplicationResult<EventDto>.Success(item.ToDto());
        }, cancellationToken);
    }

    public async Task<ApplicationResult<EventDto>> UpdateAsync(
        Guid eventId,
        SaveEventRequest request,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("events.update");
        return await unitOfWork.ExecuteAsync(async transactionCancellationToken =>
        {
            var item = await repository.FindAsync(
                CompatibilityData.SydneyTenantId,
                eventId,
                true,
                transactionCancellationToken);
            if (item is null)
            {
                return NotFound("The event no longer exists.");
            }

            var validation = await ValidateAsync(request, transactionCancellationToken);
            if (validation.Error is not null)
            {
                return ApplicationResult<EventDto>.Failure(validation.Error);
            }

            ApplyEvent(item, request, validation.Artist!, validation.Venue!);
            await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ApplicationResult<EventDto>.Success(item.ToDto());
        }, cancellationToken);
    }

    public async Task<ApplicationResult<bool>> DeleteAsync(Guid eventId, CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("events.delete");
        return await unitOfWork.ExecuteAsync(async transactionCancellationToken =>
        {
            var item = await repository.FindAsync(
                CompatibilityData.SydneyTenantId,
                eventId,
                true,
                transactionCancellationToken);
            if (item is null)
            {
                return ApplicationResult<bool>.Failure(new(
                    ApplicationErrorType.NotFound,
                    "Event not found",
                    "The event no longer exists."));
            }

            repository.Remove(item);
            await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ApplicationResult<bool>.Success(true);
        }, cancellationToken);
    }

    private async Task<(ApplicationError? Error, Artist? Artist, Venue? Venue)> ValidateAsync(
        SaveEventRequest request,
        CancellationToken cancellationToken)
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

        var artist = await repository.FindArtistAsync(
            CompatibilityData.SydneyTenantId,
            request.ArtistId,
            cancellationToken);
        var venue = await repository.FindVenueAsync(
            CompatibilityData.SydneyTenantId,
            request.VenueId,
            cancellationToken);
        if (artist is null) errors["artistId"] = ["Choose a valid artist."];
        if (venue is null) errors["venueId"] = ["Choose a valid venue."];

        return errors.Count == 0
            ? (null, artist, venue)
            : (new ApplicationError(
                ApplicationErrorType.Validation,
                "Validation failed",
                "One or more fields are invalid.",
                errors), artist, venue);
    }

    private static GigEvent BuildEvent(Guid id, SaveEventRequest request, Artist artist, Venue venue) => new()
    {
        Id = id,
        TenantId = CompatibilityData.SydneyTenantId,
        Tenant = artist.Tenant,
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

    private static ApplicationResult<EventDto> NotFound(string detail) =>
        ApplicationResult<EventDto>.Failure(new(
            ApplicationErrorType.NotFound,
            "Event not found",
            detail));
}
