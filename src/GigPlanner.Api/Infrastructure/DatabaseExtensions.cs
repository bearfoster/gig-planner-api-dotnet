using Microsoft.EntityFrameworkCore;

namespace GigPlanner.Api.Infrastructure;

public static class DatabaseExtensions
{
    public static IServiceCollection AddGigPlannerDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "SQLite";
        var connectionString = configuration.GetConnectionString("GigPlanner")
            ?? throw new InvalidOperationException("ConnectionStrings:GigPlanner is required.");

        services.AddDbContext<GigPlannerDbContext>(options =>
        {
            switch (provider.ToUpperInvariant())
            {
                case "SQLITE":
                    options.UseSqlite(connectionString);
                    break;
                case "SQLSERVER":
                    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
                    break;
                case "POSTGRESQL":
                case "POSTGRES":
                    options.UseNpgsql(connectionString, postgres => postgres.EnableRetryOnFailure());
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Unsupported database provider '{provider}'. Use SQLite, SqlServer, or PostgreSQL.");
            }
        });

        return services;
    }

    public static async Task InitializeGigPlannerDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GigPlannerDbContext>();
        var ensureCreated = app.Configuration.GetValue("Database:EnsureCreated", true);

        if (ensureCreated)
        {
            await db.Database.EnsureCreatedAsync();
        }

        await SeedData.ApplyAsync(db);
    }
}
