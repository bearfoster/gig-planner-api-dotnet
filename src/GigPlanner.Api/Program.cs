using GigPlanner.Api.Auth;
using GigPlanner.Api.Errors;
using GigPlanner.Api.Features;
using GigPlanner.Api.Features.Artists;
using GigPlanner.Api.Infrastructure;

// Create the application host and load configuration, logging and DI support.
var builder = WebApplication.CreateBuilder(args);

// Register framework services used by the HTTP/API layer.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier);
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddControllers();

// Register application and infrastructure dependencies.
// Scoped services share one instance within a request and are recreated for the next request.
builder.Services.AddScoped<IArtistService, ArtistService>();
builder.Services.AddGigPlannerDatabase(builder.Configuration);
builder.Services.AddGigPlannerAuthentication(builder.Configuration);

// Allow configured frontend origins to call the API from a browser.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    }
}));

// Build the WebApplication and its dependency-injection container.
var app = builder.Build();

// Configure the request pipeline. Middleware runs in the order shown here.
app.UseExceptionHandler();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Map operational, OpenAPI, MVC controller and Minimal API endpoints.
app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Operations");
app.MapOpenApi("/openapi/{documentName}.json");
app.MapControllers();
app.MapEventEndpoints();
app.MapDirectoryEndpoints();
app.MapMeEndpoints();

// Prepare persistent data, then start the web server until the application shuts down.
await app.InitializeGigPlannerDatabaseAsync();
await app.RunAsync();

// Expose Program to the integration-test host generated for these top-level statements.
public partial class Program;
