using GigPlanner.Api.Domain;

namespace GigPlanner.Api.Contracts;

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

public static class ContractMappings
{
    public static ArtistSummaryDto ToSummary(this Artist artist) =>
        new(artist.Id, artist.Name, artist.Genre, artist.ImageUrl);

    public static ArtistDto ToDto(this Artist artist) =>
        new(artist.Id, artist.Name, artist.Genre, artist.ImageUrl, artist.Bio, artist.Hometown, artist.WebsiteUrl);

    public static VenueSummaryDto ToSummary(this Venue venue) =>
        new(venue.Id, venue.Name, venue.Suburb, venue.ImageUrl);

    public static VenueDto ToDto(this Venue venue) =>
        new(venue.Id, venue.Name, venue.Suburb, venue.ImageUrl, venue.Address, venue.Description, venue.Capacity, venue.WebsiteUrl);

    public static EventSummaryDto ToSummary(this GigEvent item) =>
        new(item.Id, item.Name, new DateTimeOffset(item.StartsAt, TimeSpan.Zero), item.Genre, item.Status, item.Price, item.ImageUrl,
            item.Artist.ToSummary(), item.Venue.ToSummary(), item.Featured);

    public static EventDto ToDto(this GigEvent item) =>
        new(item.Id, item.Name, new DateTimeOffset(item.StartsAt, TimeSpan.Zero), item.Genre, item.Status, item.Price, item.ImageUrl,
            item.Artist.ToSummary(), item.Venue.ToSummary(), item.Featured, item.Description,
            new DateTimeOffset(item.DoorsAt, TimeSpan.Zero), item.TicketUrl, item.AgeRestriction);

    public static FavouriteDto ToDto(this Favourite favourite) =>
        new(favourite.EventId, new DateTimeOffset(favourite.CreatedAt, TimeSpan.Zero), favourite.Event.ToSummary());

    public static WeekendPlanEntryDto ToDto(this WeekendPlanEntry entry) =>
        new(entry.EventId, entry.Note, entry.Event.ToSummary());
}
