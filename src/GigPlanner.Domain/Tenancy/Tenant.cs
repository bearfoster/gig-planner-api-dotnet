namespace GigPlanner.Domain.Tenancy;

public sealed class Tenant
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
    public required string TimeZoneId { get; set; }
}
