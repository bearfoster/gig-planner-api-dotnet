using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GigPlanner.Infrastructure.Persistence;

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

internal sealed partial class DatabaseInitializer(
    GigPlannerDbContext db,
    LegacySqliteSchemaUpgrader legacyUpgrader,
    SeedData seedData,
    ILogger<DatabaseInitializer> logger) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await legacyUpgrader.UpgradeIfRequiredAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        await seedData.ApplyAsync(cancellationToken);
        LogReady(logger);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database schema and deterministic seed are ready.")]
    private static partial void LogReady(ILogger logger);
}
