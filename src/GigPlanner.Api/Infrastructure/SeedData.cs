using GigPlanner.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Api.Infrastructure;

public static class SeedData
{
    public static readonly Guid DemoUserId = Guid.Parse("99999999-9999-4999-8999-999999999999");

    public static async Task ApplyAsync(GigPlannerDbContext db)
    {
        if (await db.Artists.AnyAsync())
        {
            return;
        }

        var artists = Artists();
        var venues = Venues();
        db.AddRange(artists);
        db.AddRange(venues);
        db.Users.Add(new AppUser
        {
            Id = DemoUserId,
            Name = "Alex Chen",
            Email = "alex.chen@example.test",
            AvatarUrl = null,
            Initials = "AC"
        });
        db.Events.AddRange(Events(artists, venues));
        await db.SaveChangesAsync();
    }

    private static string Image(string id) =>
        $"https://images.unsplash.com/{id}?auto=format&fit=crop&w=1200&q=80";

    private static Artist[] Artists() =>
    [
        Artist("11111111-1111-4111-8111-111111111111", "Paul Kelly", "folk", "Adelaide / Melbourne",
            "photo-1516280440614-37939bbacd81", "One of Australia’s most enduring songwriters, bringing clear-eyed stories and a full band to Sydney."),
        Artist("22222222-2222-4222-8222-222222222222", "Ash Naylor", "rock", "Melbourne",
            "photo-1493225457124-a3eb161ffa5f", "A richly melodic guitarist and songwriter delivering a rare, close-up solo set."),
        Artist("33333333-3333-4333-8333-333333333333", "Darren Hanlon", "indie", "Gympie",
            "photo-1524368535928-5b5e00ddc76b", "Warm, funny indie-folk songs built from tiny details and quietly unforgettable choruses."),
        Artist("44444444-4444-4444-8444-444444444444", "The Harbour Lights", "indie", "Sydney",
            "photo-1501612780327-45045538702b", "Sydney dream-pop with shimmering guitars, restless drums and late-night city energy."),
        Artist("55555555-5555-4555-8555-555555555555", "Marrickville Rhythm Section", "jazz", "Marrickville",
            "photo-1415201364774-f6f0bb35f28f", "A fluid collective joining contemporary jazz with deep funk and Afrobeat grooves."),
        Artist("66666666-6666-4666-8666-666666666666", "Neon Palms", "electronic", "Eora / Sydney",
            "photo-1571266028243-d220c9c3b2d2", "Luminous live electronics and vocals made for the hour when Friday becomes Saturday.")
    ];

    private static Artist Artist(string id, string name, string genre, string hometown, string image, string bio) => new()
    {
        Id = Guid.Parse(id),
        Name = name,
        Genre = genre,
        Hometown = hometown,
        ImageUrl = Image(image),
        WebsiteUrl = null,
        Bio = bio
    };

    private static Venue[] Venues() =>
    [
        Venue("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa", "Enmore Theatre", "Newtown", "118–132 Enmore Road, Newtown NSW", 1600,
            "photo-1503095396549-807759245b35", "An art deco Sydney institution with a sweeping stage and the right amount of faded grandeur."),
        Venue("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb", "The Vanguard", "Newtown", "42 King Street, Newtown NSW", 190,
            "photo-1514525253161-7a46d19cd819", "An intimate red-curtain room known for listening audiences, dinner and beautifully close sets."),
        Venue("cccccccc-cccc-4ccc-8ccc-cccccccccccc", "Oxford Art Factory", "Darlinghurst", "38–46 Oxford Street, Darlinghurst NSW", 500,
            "photo-1521337581100-8ca9a73a5f79", "A basement live room inspired by Warhol’s Factory, built for discovery and high-volume nights."),
        Venue("dddddddd-dddd-4ddd-8ddd-dddddddddddd", "Camelot Lounge", "Marrickville", "19 Marrickville Road, Marrickville NSW", 250,
            "photo-1488841714725-bb4c32d1ac94", "A colourful warehouse cabaret room tucked beside the rail line in Marrickville."),
        Venue("eeeeeeee-eeee-4eee-8eee-eeeeeeeeeeee", "Mary’s Underground", "Circular Quay", "7 Macquarie Place, Sydney NSW", 300,
            "photo-1506157786151-b8491531f063", "A subterranean city venue pairing adventurous bookings with a bold, immediate sound.")
    ];

    private static Venue Venue(string id, string name, string suburb, string address, int capacity, string image, string description) => new()
    {
        Id = Guid.Parse(id),
        Name = name,
        Suburb = suburb,
        Address = address,
        Capacity = capacity,
        ImageUrl = Image(image),
        WebsiteUrl = null,
        Description = description
    };

    private static GigEvent[] Events(Artist[] artists, Venue[] venues) =>
    [
        Event("10000000-0000-4000-8000-000000000001", "Paul Kelly: From St Kilda to Sydney", "2026-08-07T10:00:00Z", artists[0], venues[0], "folk", "limited", 89, true),
        Event("10000000-0000-4000-8000-000000000002", "Ash Naylor — Late Solo Set", "2026-08-07T11:30:00Z", artists[1], venues[1], "rock", "available", 38, true),
        Event("10000000-0000-4000-8000-000000000003", "Darren Hanlon: Small Town Stories", "2026-08-08T09:00:00Z", artists[2], venues[3], "indie", "available", 42, true),
        Event("10000000-0000-4000-8000-000000000004", "The Harbour Lights EP Launch", "2026-08-08T11:00:00Z", artists[3], venues[2], "indie", "sold-out", 32),
        Event("10000000-0000-4000-8000-000000000005", "Sunday Standards", "2026-08-09T08:30:00Z", artists[4], venues[3], "jazz", "available", null),
        Event("10000000-0000-4000-8000-000000000006", "Neon Palms After Dark", "2026-08-14T12:00:00Z", artists[5], venues[4], "electronic", "limited", 48),
        Event("10000000-0000-4000-8000-000000000007", "Paul Kelly — Songs from the South", "2026-08-15T10:00:00Z", artists[0], venues[0], "folk", "available", 94),
        Event("10000000-0000-4000-8000-000000000008", "Marrickville Midnight Session", "2026-08-21T11:00:00Z", artists[4], venues[4], "jazz", "available", 35),
        Event("10000000-0000-4000-8000-000000000009", "Ash Naylor & Friends", "2026-08-22T10:30:00Z", artists[1], venues[2], "rock", "available", 45),
        Event("10000000-0000-4000-8000-000000000010", "Darren Hanlon — Matinee", "2026-08-23T05:00:00Z", artists[2], venues[1], "indie", "limited", 36),
        Event("10000000-0000-4000-8000-000000000011", "Neon Palms: Harbour Frequency", "2026-09-04T11:30:00Z", artists[5], venues[4], "electronic", "available", 52),
        Event("10000000-0000-4000-8000-000000000012", "Inner West All-Stars", "2026-09-05T10:00:00Z", artists[3], venues[3], "rock", "cancelled", 40)
    ];

    private static GigEvent Event(
        string id,
        string name,
        string startsAt,
        Artist artist,
        Venue venue,
        string genre,
        string status,
        decimal? price,
        bool featured = false)
    {
        var start = DateTimeOffset.Parse(startsAt, System.Globalization.CultureInfo.InvariantCulture);
        return new GigEvent
        {
            Id = Guid.Parse(id),
            Name = name,
            StartsAt = start.UtcDateTime,
            DoorsAt = start.AddHours(-1).UtcDateTime,
            ArtistId = artist.Id,
            Artist = artist,
            VenueId = venue.Id,
            Venue = venue,
            Genre = genre,
            Status = status,
            Price = price,
            Featured = featured,
            ImageUrl = artist.ImageUrl,
            AgeRestriction = "18+",
            TicketUrl = status == "sold-out" ? null : "https://example.com/tickets",
            Description = $"{artist.Name} takes over {venue.Name} for a fictional Sydney Gig Planner demonstration show. Expect a generous set, a great room and a night worth crossing town for."
        };
    }
}
