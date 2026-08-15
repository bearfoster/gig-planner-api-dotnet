using GigPlanner.Application.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace GigPlanner.Infrastructure.Persistence;

internal sealed partial class LegacySqliteSchemaUpgrader(
    GigPlannerDbContext db,
    ILogger<LegacySqliteSchemaUpgrader> logger)
{
    public async Task UpgradeIfRequiredAsync(CancellationToken cancellationToken)
    {
        if (!db.Database.IsSqlite()
            || !await TableExistsAsync("Users", cancellationToken)
            || await TableExistsAsync("Tenants", cancellationToken))
        {
            return;
        }

        LogUpgrade(logger);
        await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF;", cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await RenameLegacyTablesAsync(cancellationToken);
            var creator = db.GetService<IRelationalDatabaseCreator>();
            await creator.CreateTablesAsync(cancellationToken);
            await CopyLegacyDataAsync(cancellationToken);
            await DropLegacyTablesAsync(cancellationToken);
            await RecordInitialMigrationAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;", CancellationToken.None);
        }
    }

    private async Task<bool> TableExistsAsync(string tableName, CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "$name";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);
        var count = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture);
        return count > 0;
    }

    private Task<int> RenameLegacyTablesAsync(CancellationToken cancellationToken) => db.Database.ExecuteSqlRawAsync(
        """
        ALTER TABLE Artists RENAME TO LegacyArtists;
        ALTER TABLE Venues RENAME TO LegacyVenues;
        ALTER TABLE Events RENAME TO LegacyEvents;
        ALTER TABLE Users RENAME TO LegacyUsers;
        ALTER TABLE Favourites RENAME TO LegacyFavourites;
        ALTER TABLE WeekendPlanEntries RENAME TO LegacyWeekendPlanEntries;
        DROP INDEX IF EXISTS IX_Users_Email;
        DROP INDEX IF EXISTS IX_Events_ArtistId;
        DROP INDEX IF EXISTS IX_Events_VenueId;
        DROP INDEX IF EXISTS IX_Favourites_EventId;
        DROP INDEX IF EXISTS IX_WeekendPlanEntries_EventId;
        """,
        cancellationToken);

    private Task<int> CopyLegacyDataAsync(CancellationToken cancellationToken)
    {
        var tenantId = CompatibilityData.SydneyTenantId.ToString();
        return db.Database.ExecuteSqlInterpolatedAsync($$"""
            INSERT INTO Tenants (Id, Name, TimeZoneId)
            VALUES ({{tenantId}}, 'Sydney Gig Planner', 'Australia/Sydney');

            INSERT INTO Users (Id, Name, Email, AvatarUrl, Initials)
            SELECT Id, Name, Email, AvatarUrl, Initials FROM LegacyUsers;

            INSERT INTO Artists (Id, TenantId, Name, Genre, Hometown, ImageUrl, WebsiteUrl, Bio)
            SELECT Id, {{tenantId}}, Name, Genre, Hometown, ImageUrl, WebsiteUrl, Bio FROM LegacyArtists;

            INSERT INTO Venues (Id, TenantId, Name, Suburb, Address, Capacity, ImageUrl, WebsiteUrl, Description)
            SELECT Id, {{tenantId}}, Name, Suburb, Address, Capacity, ImageUrl, WebsiteUrl, Description FROM LegacyVenues;

            INSERT INTO Events (Id, TenantId, Name, StartsAt, DoorsAt, Genre, Status, Price, ImageUrl, Description, TicketUrl, AgeRestriction, Featured, ArtistId, VenueId)
            SELECT Id, {{tenantId}}, Name, StartsAt, DoorsAt, Genre, Status, Price, ImageUrl, Description, TicketUrl, AgeRestriction, Featured, ArtistId, VenueId
            FROM LegacyEvents;

            INSERT INTO Favourites (TenantId, UserId, EventId, CreatedAt)
            SELECT {{tenantId}}, UserId, EventId, CreatedAt FROM LegacyFavourites;

            INSERT INTO WeekendPlanEntries (TenantId, UserId, Weekend, EventId, Note)
            SELECT {{tenantId}}, UserId, Weekend, EventId, Note FROM LegacyWeekendPlanEntries;
            """, cancellationToken);
    }

    private Task<int> DropLegacyTablesAsync(CancellationToken cancellationToken) => db.Database.ExecuteSqlRawAsync(
        """
        DROP TABLE LegacyFavourites;
        DROP TABLE LegacyWeekendPlanEntries;
        DROP TABLE LegacyEvents;
        DROP TABLE LegacyArtists;
        DROP TABLE LegacyVenues;
        DROP TABLE LegacyUsers;
        """,
        cancellationToken);

    private async Task RecordInitialMigrationAsync(CancellationToken cancellationToken)
    {
        var migrationId = db.Database.GetMigrations().Single();
        await db.Database.ExecuteSqlInterpolatedAsync($$"""
            CREATE TABLE IF NOT EXISTS __EFMigrationsHistory (
                MigrationId TEXT NOT NULL CONSTRAINT PK___EFMigrationsHistory PRIMARY KEY,
                ProductVersion TEXT NOT NULL
            );
            INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
            VALUES ({{migrationId}}, '10.0.10');
            """, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Upgrading the legacy SQLite schema to the tenant-aware migration baseline.")]
    private static partial void LogUpgrade(ILogger logger);
}
