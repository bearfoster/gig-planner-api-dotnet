using GigPlanner.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Api.Infrastructure;

public sealed class GigPlannerDbContext(DbContextOptions<GigPlannerDbContext> options) : DbContext(options)
{
    public DbSet<Artist> Artists => Set<Artist>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<GigEvent> Events => Set<GigEvent>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Favourite> Favourites => Set<Favourite>();
    public DbSet<WeekendPlanEntry> WeekendPlanEntries => Set<WeekendPlanEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Artist>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Genre).HasMaxLength(32);
            entity.Property(x => x.Hometown).HasMaxLength(160);
            entity.Property(x => x.ImageUrl).HasMaxLength(2048);
            entity.Property(x => x.WebsiteUrl).HasMaxLength(2048);
        });

        modelBuilder.Entity<Venue>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Suburb).HasMaxLength(120);
            entity.Property(x => x.Address).HasMaxLength(240);
            entity.Property(x => x.ImageUrl).HasMaxLength(2048);
            entity.Property(x => x.WebsiteUrl).HasMaxLength(2048);
        });

        modelBuilder.Entity<GigEvent>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Genre).HasMaxLength(32);
            entity.Property(x => x.Status).HasMaxLength(32);
            entity.Property(x => x.Price).HasPrecision(10, 2);
            entity.Property(x => x.ImageUrl).HasMaxLength(2048);
            entity.Property(x => x.TicketUrl).HasMaxLength(2048);
            entity.Property(x => x.AgeRestriction).HasMaxLength(32);
            entity.HasOne(x => x.Artist).WithMany(x => x.Events).HasForeignKey(x => x.ArtistId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Venue).WithMany(x => x.Events).HasForeignKey(x => x.VenueId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Name).HasMaxLength(160);
            entity.Property(x => x.Email).HasMaxLength(320);
            entity.Property(x => x.AvatarUrl).HasMaxLength(2048);
            entity.Property(x => x.Initials).HasMaxLength(8);
        });

        modelBuilder.Entity<Favourite>(entity =>
        {
            entity.HasKey(x => new { x.UserId, x.EventId });
            entity.HasOne(x => x.User).WithMany(x => x.Favourites).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Event).WithMany(x => x.Favourites).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WeekendPlanEntry>(entity =>
        {
            entity.HasKey(x => new { x.UserId, x.Weekend, x.EventId });
            entity.Property(x => x.Note).HasMaxLength(500);
            entity.HasOne(x => x.User).WithMany(x => x.PlanEntries).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Event).WithMany(x => x.PlanEntries).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
