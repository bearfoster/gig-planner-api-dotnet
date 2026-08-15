using GigPlanner.Domain.Catalogue;

namespace GigPlanner.Domain.Identity;

public sealed class AppUser
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public string? AvatarUrl { get; set; }
    public required string Initials { get; set; }
    public ICollection<Favourite> Favourites { get; set; } = [];
    public ICollection<WeekendPlanEntry> PlanEntries { get; set; } = [];
}
