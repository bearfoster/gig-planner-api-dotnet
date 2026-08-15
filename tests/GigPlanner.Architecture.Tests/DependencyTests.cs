using GigPlanner.Application.Artists;
using GigPlanner.Infrastructure.Persistence;
using GigPlanner.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GigPlanner.Architecture.Tests;

public sealed class DependencyTests
{
    [Theory]
    [InlineData(typeof(GigPlanner.Domain.Tenancy.Tenant), "Microsoft.EntityFrameworkCore")]
    [InlineData(typeof(GigPlanner.Domain.Tenancy.Tenant), "GigPlanner.Infrastructure")]
    [InlineData(typeof(IArtistService), "Microsoft.EntityFrameworkCore")]
    [InlineData(typeof(IArtistService), "GigPlanner.Infrastructure")]
    public void InnerAssembliesDoNotReferenceOuterLayers(Type marker, string forbiddenAssembly)
    {
        Assert.DoesNotContain(
            marker.Assembly.GetReferencedAssemblies(),
            reference => reference.Name!.StartsWith(forbiddenAssembly, StringComparison.Ordinal));
    }

    [Fact]
    public void ApplicationPortsExposeNeitherQueryableNorGenericRepositories()
    {
        var application = typeof(IArtistService).Assembly;
        Assert.DoesNotContain(application.GetTypes(), type =>
            type.IsInterface && type.IsGenericTypeDefinition && type.Name.StartsWith("IRepository", StringComparison.Ordinal));
        Assert.DoesNotContain(
            application.GetTypes().SelectMany(type => type.GetMethods()),
            method => method.ReturnType.IsGenericType
                && method.ReturnType.GetGenericTypeDefinition() == typeof(IQueryable<>));
    }

    [Fact]
    public async Task IdleWorkerBuildsStartsAndReportsHealthy()
    {
        var builder = WorkerHost.CreateBuilder(["--ConnectionStrings:GigPlanner=Data Source=:memory:"]);
        using var host = builder.Build();
        await host.StartAsync(CancellationToken.None);

        var health = await host.Services.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(CancellationToken.None);

        Assert.Equal(HealthStatus.Healthy, health.Status);
        await host.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ApiAssemblyDoesNotReferenceEntityFrameworkCoreDirectly()
    {
        Assert.DoesNotContain(
            typeof(GigPlanner.Api.Controllers.ArtistsController).Assembly.GetReferencedAssemblies(),
            reference => reference.Name!.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
    }
}
