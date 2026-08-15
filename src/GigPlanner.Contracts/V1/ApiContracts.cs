namespace GigPlanner.Contracts.V1;

public sealed record HealthResponse(string Status);

public sealed record ArtistSummaryDto(Guid Id, string Name, string Genre, string ImageUrl);

public sealed record ArtistDto(
    Guid Id,
    string Name,
    string Genre,
    string ImageUrl,
    string Bio,
    string Hometown,
    string? WebsiteUrl);

public sealed record VenueSummaryDto(Guid Id, string Name, string Suburb, string ImageUrl);

public sealed record VenueDto(
    Guid Id,
    string Name,
    string Suburb,
    string ImageUrl,
    string Address,
    string Description,
    int Capacity,
    string? WebsiteUrl);

public sealed record EventSummaryDto(
    Guid Id,
    string Name,
    DateTimeOffset StartsAt,
    string Genre,
    string Status,
    decimal? Price,
    string ImageUrl,
    ArtistSummaryDto Artist,
    VenueSummaryDto Venue,
    bool Featured);

public sealed record EventDto(
    Guid Id,
    string Name,
    DateTimeOffset StartsAt,
    string Genre,
    string Status,
    decimal? Price,
    string ImageUrl,
    ArtistSummaryDto Artist,
    VenueSummaryDto Venue,
    bool Featured,
    string Description,
    DateTimeOffset DoorsAt,
    string? TicketUrl,
    string AgeRestriction);

public sealed record PagedEventsDto(
    IReadOnlyList<EventSummaryDto> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);

public sealed record CurrentUserDto(
    Guid Id,
    string Name,
    string Email,
    string? AvatarUrl,
    string Initials,
    IReadOnlyList<string> Roles);

public sealed record FavouriteDto(Guid EventId, DateTimeOffset CreatedAt, EventSummaryDto Event);
public sealed record WeekendPlanEntryDto(Guid EventId, string Note, EventSummaryDto Event);
public sealed record WeekendPlanDto(DateOnly Weekend, IReadOnlyList<WeekendPlanEntryDto> Entries);
public sealed record AddFavouriteRequest(Guid EventId);
public sealed record AddWeekendPlanEntryRequest(Guid EventId, string? Note = "");
public sealed record UpdateWeekendPlanEntryRequest(string Note);

public sealed record SaveEventRequest(
    string Name,
    DateTimeOffset StartsAt,
    DateTimeOffset DoorsAt,
    string Genre,
    string Status,
    decimal? Price,
    string ImageUrl,
    Guid ArtistId,
    Guid VenueId,
    string Description,
    string? TicketUrl,
    string AgeRestriction,
    bool Featured = false);
