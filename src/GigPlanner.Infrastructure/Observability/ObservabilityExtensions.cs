using GigPlanner.Application.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace GigPlanner.Infrastructure.Observability;

public static class ObservabilityExtensions
{
    public static ILoggingBuilder AddGigPlannerStructuredTelemetry(
        this ILoggingBuilder logging,
        string serviceName)
    {
        logging.AddOpenTelemetry(options =>
        {
            options.SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(serviceName));
            options.IncludeScopes = true;
            options.IncludeFormattedMessage = false;
            options.ParseStateValues = true;
        });
        return logging;
    }

    public static IServiceCollection AddGigPlannerObservability(
        this IServiceCollection services,
        string serviceName,
        bool instrumentAspNetCore = false)
    {
        var telemetry = services.AddOpenTelemetry().ConfigureResource(resource => resource.AddService(serviceName));
        telemetry.WithTracing(tracing =>
        {
            tracing.AddSource(GigPlannerDiagnostics.ActivitySourceName).AddHttpClientInstrumentation();
            if (instrumentAspNetCore) tracing.AddAspNetCoreInstrumentation();
        });
        telemetry.WithMetrics(metrics =>
        {
            metrics.AddMeter(GigPlannerDiagnostics.MeterName).AddRuntimeInstrumentation().AddHttpClientInstrumentation();
            if (instrumentAspNetCore) metrics.AddAspNetCoreInstrumentation();
        });
        return services;
    }
}
