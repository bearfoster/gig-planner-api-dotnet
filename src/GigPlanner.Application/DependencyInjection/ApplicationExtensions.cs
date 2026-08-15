using GigPlanner.Application.Artists;
using GigPlanner.Application.Events;
using GigPlanner.Application.Personal;
using GigPlanner.Application.Venues;
using Microsoft.Extensions.DependencyInjection;

namespace GigPlanner.Application.DependencyInjection;

public static class ApplicationExtensions
{
    public static IServiceCollection AddGigPlannerApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IArtistService, ArtistService>();
        services.AddScoped<IVenueService, VenueService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IPersonalService, PersonalService>();
        return services;
    }
}
