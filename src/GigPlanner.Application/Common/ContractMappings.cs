using GigPlanner.Contracts.V1;
using GigPlanner.Domain.Catalogue;

namespace GigPlanner.Application.Common;

internal static class ContractMappings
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
        new(item.Id, item.Name, AsUtcOffset(item.StartsAt), item.Genre, item.Status, item.Price, item.ImageUrl,
            item.Artist.ToSummary(), item.Venue.ToSummary(), item.Featured);

    public static EventDto ToDto(this GigEvent item) =>
        new(item.Id, item.Name, AsUtcOffset(item.StartsAt), item.Genre, item.Status, item.Price, item.ImageUrl,
            item.Artist.ToSummary(), item.Venue.ToSummary(), item.Featured, item.Description,
            AsUtcOffset(item.DoorsAt), item.TicketUrl, item.AgeRestriction);

    public static FavouriteDto ToDto(this Favourite favourite) =>
        new(favourite.EventId, AsUtcOffset(favourite.CreatedAt), favourite.Event.ToSummary());

    public static WeekendPlanEntryDto ToDto(this WeekendPlanEntry entry) =>
        new(entry.EventId, entry.Note, entry.Event.ToSummary());

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
