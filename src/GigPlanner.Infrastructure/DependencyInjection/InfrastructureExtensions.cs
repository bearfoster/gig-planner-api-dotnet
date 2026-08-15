using GigPlanner.Application.Artists;
using GigPlanner.Application.Common;
using GigPlanner.Application.Events;
using GigPlanner.Application.Personal;
using GigPlanner.Application.Venues;
using GigPlanner.Infrastructure.Persistence;
using GigPlanner.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GigPlanner.Infrastructure.DependencyInjection;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddGigPlannerInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "SQLite";
        var connectionString = configuration.GetConnectionString("GigPlanner")
            ?? throw new InvalidOperationException("ConnectionStrings:GigPlanner is required.");

        services.AddDbContext<GigPlannerDbContext>(options => ConfigureProvider(options, provider, connectionString));
        services.AddScoped<IArtistRepository, ArtistRepository>();
        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IPersonalRepository, PersonalRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<SeedData>();
        services.AddScoped<LegacySqliteSchemaUpgrader>();
        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();
        return services;
    }

    private static void ConfigureProvider(DbContextOptionsBuilder options, string provider, string connectionString)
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
    }
}
