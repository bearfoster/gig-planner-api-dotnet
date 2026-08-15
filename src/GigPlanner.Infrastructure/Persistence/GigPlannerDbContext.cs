using GigPlanner.Domain.Catalogue;
using GigPlanner.Domain.Identity;
using GigPlanner.Domain.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Infrastructure.Persistence;

public sealed class GigPlannerDbContext(DbContextOptions<GigPlannerDbContext> options) : DbContext(options)
{
    internal DbSet<Tenant> Tenants => Set<Tenant>();
    internal DbSet<Artist> Artists => Set<Artist>();
    internal DbSet<Venue> Venues => Set<Venue>();
    internal DbSet<GigEvent> Events => Set<GigEvent>();
    internal DbSet<AppUser> Users => Set<AppUser>();
    internal DbSet<Favourite> Favourites => Set<Favourite>();
    internal DbSet<WeekendPlanEntry> WeekendPlanEntries => Set<WeekendPlanEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(160);
            entity.Property(x => x.TimeZoneId).HasMaxLength(100);
        });

        modelBuilder.Entity<Artist>(entity =>
        {
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Genre).HasMaxLength(32);
            entity.Property(x => x.Hometown).HasMaxLength(160);
            entity.Property(x => x.ImageUrl).HasMaxLength(2048);
            entity.Property(x => x.WebsiteUrl).HasMaxLength(2048);
        });

        modelBuilder.Entity<Venue>(entity =>
        {
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Suburb).HasMaxLength(120);
            entity.Property(x => x.Address).HasMaxLength(240);
            entity.Property(x => x.ImageUrl).HasMaxLength(2048);
            entity.Property(x => x.WebsiteUrl).HasMaxLength(2048);
        });

        modelBuilder.Entity<GigEvent>(entity =>
        {
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Genre).HasMaxLength(32);
            entity.Property(x => x.Status).HasMaxLength(32);
            entity.Property(x => x.Price).HasPrecision(10, 2);
            entity.Property(x => x.ImageUrl).HasMaxLength(2048);
            entity.Property(x => x.TicketUrl).HasMaxLength(2048);
            entity.Property(x => x.AgeRestriction).HasMaxLength(32);
            entity.HasOne(x => x.Artist).WithMany(x => x.Events)
                .HasForeignKey(x => new { x.TenantId, x.ArtistId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Venue).WithMany(x => x.Events)
                .HasForeignKey(x => new { x.TenantId, x.VenueId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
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
            entity.HasKey(x => new { x.TenantId, x.UserId, x.EventId });
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.User).WithMany(x => x.Favourites).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Event).WithMany(x => x.Favourites)
                .HasForeignKey(x => new { x.TenantId, x.EventId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WeekendPlanEntry>(entity =>
        {
            entity.HasKey(x => new { x.TenantId, x.UserId, x.Weekend, x.EventId });
            entity.Property(x => x.Note).HasMaxLength(500);
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.User).WithMany(x => x.PlanEntries).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Event).WithMany(x => x.PlanEntries)
                .HasForeignKey(x => new { x.TenantId, x.EventId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
