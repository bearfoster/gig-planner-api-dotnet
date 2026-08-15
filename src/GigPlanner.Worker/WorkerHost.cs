using GigPlanner.Infrastructure.DependencyInjection;
using GigPlanner.Infrastructure.Observability;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GigPlanner.Worker;

public static class WorkerHost
{
    public static HostApplicationBuilder CreateBuilder(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.AddGigPlannerStructuredTelemetry("GigPlanner.Worker");
        builder.Services.AddGigPlannerInfrastructure(builder.Configuration);
        builder.Services.AddGigPlannerObservability("GigPlanner.Worker");
        builder.Services.AddHealthChecks().AddCheck(
            "worker",
            () => HealthCheckResult.Healthy("Idle background-processing host is ready."));
        builder.Services.AddHostedService<IdleWorker>();
        return builder;
    }
}

internal sealed partial class IdleWorker(ILogger<IdleWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogReady(logger);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Worker is ready; no Phase 3 background handlers are registered.")]
    private static partial void LogReady(ILogger logger);
}
