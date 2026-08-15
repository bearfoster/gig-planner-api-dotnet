using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace GigPlanner.Application.Common;

public static class GigPlannerDiagnostics
{
    public const string ActivitySourceName = "GigPlanner.Application";
    public const string MeterName = "GigPlanner.Application";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
    public static readonly Meter Meter = new(MeterName);
    public static readonly Counter<long> UseCases = Meter.CreateCounter<long>("gigplanner.use_case.count");

    public static Activity? StartUseCase(string name)
    {
        UseCases.Add(1, new KeyValuePair<string, object?>("use_case", name));
        return ActivitySource.StartActivity(name, ActivityKind.Internal);
    }
}
