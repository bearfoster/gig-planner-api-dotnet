using GigPlanner.Domain.Identity;
using GigPlanner.Domain.Tenancy;

namespace GigPlanner.Domain.Catalogue;

public sealed class Artist
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public required Tenant Tenant { get; init; }
    public required string Name { get; set; }
    public required string Genre { get; set; }
    public required string Hometown { get; set; }
    public required string ImageUrl { get; set; }
    public string? WebsiteUrl { get; set; }
    public required string Bio { get; set; }
    public ICollection<GigEvent> Events { get; set; } = [];
}

public sealed class Venue
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public required Tenant Tenant { get; init; }
    public required string Name { get; set; }
    public required string Suburb { get; set; }
    public required string Address { get; set; }
    public int Capacity { get; set; }
    public required string ImageUrl { get; set; }
    public string? WebsiteUrl { get; set; }
    public required string Description { get; set; }
    public ICollection<GigEvent> Events { get; set; } = [];
}

public sealed class GigEvent
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public required Tenant Tenant { get; init; }
    public required string Name { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime DoorsAt { get; set; }
    public required string Genre { get; set; }
    public required string Status { get; set; }
    public decimal? Price { get; set; }
    public required string ImageUrl { get; set; }
    public required string Description { get; set; }
    public string? TicketUrl { get; set; }
    public required string AgeRestriction { get; set; }
    public bool Featured { get; set; }
    public Guid ArtistId { get; set; }
    public required Artist Artist { get; set; }
    public Guid VenueId { get; set; }
    public required Venue Venue { get; set; }
    public ICollection<Favourite> Favourites { get; set; } = [];
    public ICollection<WeekendPlanEntry> PlanEntries { get; set; } = [];
}

public sealed class Favourite
{
    public Guid TenantId { get; init; }
    public required Tenant Tenant { get; init; }
    public Guid UserId { get; init; }
    public required AppUser User { get; init; }
    public Guid EventId { get; init; }
    public required GigEvent Event { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class WeekendPlanEntry
{
    public Guid TenantId { get; init; }
    public required Tenant Tenant { get; init; }
    public Guid UserId { get; init; }
    public required AppUser User { get; init; }
    public DateOnly Weekend { get; init; }
    public Guid EventId { get; init; }
    public required GigEvent Event { get; set; }
    public required string Note { get; set; }
}
