using GigPlanner.Application.Common;
using GigPlanner.Domain.Catalogue;
using GigPlanner.Domain.Tenancy;
using GigPlanner.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace GigPlanner.Infrastructure.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public async Task CleanDatabaseMigratesAndSeedsDeterministically()
    {
        await using var database = TestDatabase.Create();
        await database.InitializeAsync();
        await database.InitializeAsync();

        Assert.Equal(1, await database.Context.Tenants.CountAsync(CancellationToken.None));
        Assert.Equal(6, await database.Context.Artists.CountAsync(CancellationToken.None));
        Assert.Equal(5, await database.Context.Venues.CountAsync(CancellationToken.None));
        Assert.Equal(12, await database.Context.Events.CountAsync(CancellationToken.None));
        Assert.All(await database.Context.Artists.ToListAsync(CancellationToken.None),
            item => Assert.Equal(CompatibilityData.SydneyTenantId, item.TenantId));
        Assert.All(await database.Context.Venues.ToListAsync(CancellationToken.None),
            item => Assert.Equal(CompatibilityData.SydneyTenantId, item.TenantId));
        Assert.All(await database.Context.Events.ToListAsync(CancellationToken.None),
            item => Assert.Equal(CompatibilityData.SydneyTenantId, item.TenantId));
        Assert.Single(await database.Context.Database.GetAppliedMigrationsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task CompositeForeignKeyRejectsCrossTenantCatalogueRelationship()
    {
        await using var database = TestDatabase.Create();
        await database.InitializeAsync();
        var otherTenant = new Tenant { Id = Guid.NewGuid(), Name = "Other", TimeZoneId = "Australia/Perth" };
        var otherVenue = new Venue
        {
            Id = Guid.NewGuid(),
            TenantId = otherTenant.Id,
            Tenant = otherTenant,
            Name = "Other venue",
            Suburb = "Perth",
            Address = "Address",
            Capacity = 10,
            ImageUrl = "https://example.test/venue.jpg",
            Description = "Description"
        };
        database.Context.AddRange(otherTenant, otherVenue);
        await database.Context.SaveChangesAsync(CancellationToken.None);
        var sydneyArtist = await database.Context.Artists.FirstAsync(CancellationToken.None);
        database.Context.Events.Add(new GigEvent
        {
            Id = Guid.NewGuid(),
            TenantId = otherTenant.Id,
            Tenant = otherTenant,
            Name = "Invalid relationship",
            StartsAt = DateTime.UtcNow,
            DoorsAt = DateTime.UtcNow,
            Genre = "rock",
            Status = "available",
            ImageUrl = "https://example.test/event.jpg",
            Description = "Description",
            AgeRestriction = "18+",
            ArtistId = sydneyArtist.Id,
            Artist = sydneyArtist,
            VenueId = otherVenue.Id,
            Venue = otherVenue
        });

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            database.Context.SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task LegacySqliteSchemaIsRebuiltAndAssignedToSydneyTenant()
    {
        await using var database = TestDatabase.Create();
        await database.CreateLegacySchemaAsync();

        await database.InitializeAsync();

        Assert.Equal(12, await database.Context.Events.CountAsync(CancellationToken.None));
        Assert.All(await database.Context.Events.ToListAsync(CancellationToken.None),
            item => Assert.Equal(CompatibilityData.SydneyTenantId, item.TenantId));
        Assert.Single(await database.Context.Database.GetAppliedMigrationsAsync(CancellationToken.None));
        var foreignKeys = await database.ScalarAsync<long>(
            "SELECT COUNT(*) FROM pragma_foreign_key_list('Events') WHERE \"from\" = 'TenantId';");
        Assert.True(foreignKeys >= 2);
    }

    [Fact]
    public async Task LegacyRowsAndRelationshipsKeepTheirStableIdentifiers()
    {
        await using var database = TestDatabase.Create();
        await database.CreateLegacySchemaAsync();
        await database.SeedLegacyRowGraphAsync();

        await database.InitializeAsync();

        var item = await database.Context.Events.SingleAsync(CancellationToken.None);
        var favourite = await database.Context.Favourites.SingleAsync(CancellationToken.None);
        var entry = await database.Context.WeekendPlanEntries.SingleAsync(CancellationToken.None);
        Assert.Equal(Guid.Parse("10000000-0000-4000-8000-000000000001"), item.Id);
        Assert.Equal(Guid.Parse("11111111-1111-4111-8111-111111111111"), item.ArtistId);
        Assert.Equal(Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"), item.VenueId);
        Assert.Equal(item.Id, favourite.EventId);
        Assert.Equal(item.Id, entry.EventId);
        Assert.Equal(CompatibilityData.SydneyTenantId, favourite.TenantId);
        Assert.Equal(CompatibilityData.SydneyTenantId, entry.TenantId);
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly string _path;
        private readonly DatabaseInitializer _initializer;

        private TestDatabase(string path, GigPlannerDbContext context)
        {
            _path = path;
            Context = context;
            var seed = new SeedData(context);
            var upgrader = new LegacySqliteSchemaUpgrader(context, NullLogger<LegacySqliteSchemaUpgrader>.Instance);
            _initializer = new DatabaseInitializer(context, upgrader, seed, NullLogger<DatabaseInitializer>.Instance);
        }

        public GigPlannerDbContext Context { get; }

        public static TestDatabase Create()
        {
            var path = Path.Combine(Path.GetTempPath(), $"gig-planner-persistence-{Guid.NewGuid():N}.db");
            var options = new DbContextOptionsBuilder<GigPlannerDbContext>()
                .UseSqlite($"Data Source={path}")
                .Options;
            return new TestDatabase(path, new GigPlannerDbContext(options));
        }

        public Task InitializeAsync() => _initializer.InitializeAsync(CancellationToken.None);

        public async Task CreateLegacySchemaAsync()
        {
            await Context.Database.EnsureCreatedAsync(CancellationToken.None);
            await Context.Database.EnsureDeletedAsync(CancellationToken.None);
            await Context.Database.ExecuteSqlRawAsync(LegacySchema, CancellationToken.None);
        }

        public Task<int> SeedLegacyRowGraphAsync() => Context.Database.ExecuteSqlRawAsync(
            LegacyRowGraph,
            CancellationToken.None);

        public async Task<T> ScalarAsync<T>(string sql)
        {
            await Context.Database.OpenConnectionAsync(CancellationToken.None);
            await using var command = Context.Database.GetDbConnection().CreateCommand();
            command.CommandText = sql;
            var value = await command.ExecuteScalarAsync(CancellationToken.None)
                ?? throw new InvalidOperationException("Scalar query returned null.");
            return (T)Convert.ChangeType(
                value,
                typeof(T),
                System.Globalization.CultureInfo.InvariantCulture);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            if (File.Exists(_path)) File.Delete(_path);
        }

        private const string LegacySchema = """
            CREATE TABLE Artists (Id TEXT NOT NULL PRIMARY KEY, Name TEXT NOT NULL, Genre TEXT NOT NULL, Hometown TEXT NOT NULL, ImageUrl TEXT NOT NULL, WebsiteUrl TEXT NULL, Bio TEXT NOT NULL);
            CREATE TABLE Venues (Id TEXT NOT NULL PRIMARY KEY, Name TEXT NOT NULL, Suburb TEXT NOT NULL, Address TEXT NOT NULL, Capacity INTEGER NOT NULL, ImageUrl TEXT NOT NULL, WebsiteUrl TEXT NULL, Description TEXT NOT NULL);
            CREATE TABLE Users (Id TEXT NOT NULL PRIMARY KEY, Name TEXT NOT NULL, Email TEXT NOT NULL, AvatarUrl TEXT NULL, Initials TEXT NOT NULL);
            CREATE UNIQUE INDEX IX_Users_Email ON Users (Email);
            CREATE TABLE Events (Id TEXT NOT NULL PRIMARY KEY, Name TEXT NOT NULL, StartsAt TEXT NOT NULL, DoorsAt TEXT NOT NULL, Genre TEXT NOT NULL, Status TEXT NOT NULL, Price TEXT NULL, ImageUrl TEXT NOT NULL, Description TEXT NOT NULL, TicketUrl TEXT NULL, AgeRestriction TEXT NOT NULL, Featured INTEGER NOT NULL, ArtistId TEXT NOT NULL, VenueId TEXT NOT NULL);
            CREATE INDEX IX_Events_ArtistId ON Events (ArtistId);
            CREATE INDEX IX_Events_VenueId ON Events (VenueId);
            CREATE TABLE Favourites (UserId TEXT NOT NULL, EventId TEXT NOT NULL, CreatedAt TEXT NOT NULL, PRIMARY KEY (UserId, EventId));
            CREATE INDEX IX_Favourites_EventId ON Favourites (EventId);
            CREATE TABLE WeekendPlanEntries (UserId TEXT NOT NULL, Weekend TEXT NOT NULL, EventId TEXT NOT NULL, Note TEXT NOT NULL, PRIMARY KEY (UserId, Weekend, EventId));
            CREATE INDEX IX_WeekendPlanEntries_EventId ON WeekendPlanEntries (EventId);
            """;

        private const string LegacyRowGraph = """
            INSERT INTO Users VALUES ('99999999-9999-4999-8999-999999999999', 'Alex Chen', 'alex.chen@example.test', NULL, 'AC');
            INSERT INTO Artists VALUES ('11111111-1111-4111-8111-111111111111', 'Paul Kelly', 'folk', 'Melbourne', 'https://example.test/artist.jpg', NULL, 'Bio');
            INSERT INTO Venues VALUES ('aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa', 'Enmore Theatre', 'Newtown', 'Address', 1600, 'https://example.test/venue.jpg', NULL, 'Description');
            INSERT INTO Events VALUES ('10000000-0000-4000-8000-000000000001', 'Event', '2026-08-07 10:00:00', '2026-08-07 09:00:00', 'folk', 'available', '89', 'https://example.test/event.jpg', 'Description', NULL, '18+', 1, '11111111-1111-4111-8111-111111111111', 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa');
            INSERT INTO Favourites VALUES ('99999999-9999-4999-8999-999999999999', '10000000-0000-4000-8000-000000000001', '2026-08-01 00:00:00');
            INSERT INTO WeekendPlanEntries VALUES ('99999999-9999-4999-8999-999999999999', '2026-08-07', '10000000-0000-4000-8000-000000000001', 'Doors at nine');
            """;
    }
}
