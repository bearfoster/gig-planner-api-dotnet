using System.Reflection;
using GigPlanner.Api.Auth;
using GigPlanner.Api.Errors;
using GigPlanner.Api.Features;
using GigPlanner.Application.DependencyInjection;
using GigPlanner.Contracts.V1;
using GigPlanner.Infrastructure.DependencyInjection;
using GigPlanner.Infrastructure.Observability;
using GigPlanner.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddGigPlannerStructuredTelemetry("GigPlanner.Api");

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = ApiResults.GetTraceId(context.HttpContext);
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddGigPlannerApplication();
builder.Services.AddGigPlannerInfrastructure(builder.Configuration);
builder.Services.AddGigPlannerObservability("GigPlanner.Api", instrumentAspNetCore: true);
builder.Services.AddGigPlannerAuthentication(builder.Configuration);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    }
}));

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new HealthResponse("healthy")))
    .WithTags("Operations")
    .Produces<HealthResponse>();
app.MapOpenApi("/openapi/{documentName}.json");
app.MapControllers();
app.MapEventEndpoints();
app.MapDirectoryEndpoints();
app.MapMeEndpoints();

var entryAssemblyName = Assembly.GetEntryAssembly()?.GetName().Name;
if (entryAssemblyName is null || !entryAssemblyName.StartsWith("GetDocument", StringComparison.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
    await initializer.InitializeAsync();
}

await app.RunAsync();

public partial class Program;
