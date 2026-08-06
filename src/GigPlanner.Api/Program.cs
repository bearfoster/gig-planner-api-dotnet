using GigPlanner.Api.Auth;
using GigPlanner.Api.Features;
using GigPlanner.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddGigPlannerDatabase(builder.Configuration);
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

app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Operations");
app.MapOpenApi("/openapi/{documentName}.json");
app.MapEventEndpoints();
app.MapDirectoryEndpoints();
app.MapMeEndpoints();

await app.InitializeGigPlannerDatabaseAsync();
await app.RunAsync();

public partial class Program;
