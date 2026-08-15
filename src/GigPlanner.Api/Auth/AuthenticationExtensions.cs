using System.Security.Claims;
using System.Text.Encodings.Web;
using GigPlanner.Application.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.Options;

namespace GigPlanner.Api.Auth;

public static class AuthenticationExtensions
{
    public const string DevelopmentHeaderScheme = "DevelopmentHeader";

    public static IServiceCollection AddGigPlannerAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var mode = configuration["Authentication:Mode"] ?? DevelopmentHeaderScheme;

        if (mode.Equals(DevelopmentHeaderScheme, StringComparison.OrdinalIgnoreCase))
        {
            services
                .AddAuthentication(DevelopmentHeaderScheme)
                .AddScheme<AuthenticationSchemeOptions, DevelopmentHeaderAuthenticationHandler>(
                    DevelopmentHeaderScheme,
                    _ => { });
        }
        else if (mode.Equals("JwtBearer", StringComparison.OrdinalIgnoreCase))
        {
            var authority = configuration["Authentication:Authority"];
            var audience = configuration["Authentication:Audience"];
            if (string.IsNullOrWhiteSpace(authority) || string.IsNullOrWhiteSpace(audience))
            {
                throw new InvalidOperationException(
                    "Authentication:Authority and Authentication:Audience are required in JwtBearer mode.");
            }

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = authority;
                    options.Audience = audience;
                    options.RequireHttpsMetadata = configuration.GetValue("Authentication:RequireHttpsMetadata", true);
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters.NameClaimType = "name";
                    options.TokenValidationParameters.RoleClaimType = "role";
                });
        }
        else
        {
            throw new InvalidOperationException(
                $"Unsupported authentication mode '{mode}'. Use DevelopmentHeader or JwtBearer.");
        }

        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, AuthorizationProblemResultHandler>();
        return services;
    }

    public static bool TryGetActorId(this ClaimsPrincipal principal, out Guid actorId)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        return Guid.TryParse(value, out actorId);
    }

    public static IReadOnlyList<string> GetRoles(this ClaimsPrincipal principal)
    {
        var roleClaimType = (principal.Identity as ClaimsIdentity)?.RoleClaimType ?? ClaimTypes.Role;
        return principal.Claims
            .Where(claim => claim.Type == roleClaimType || claim.Type == ClaimTypes.Role || claim.Type == "role")
            .Select(claim => claim.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(role => role)
            .ToArray();
    }
}

public sealed class DevelopmentHeaderAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var isAdmin = Request.Headers.TryGetValue("X-Mock-Role", out var value)
            && value.Any(role => string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, CompatibilityData.DemoUserId.ToString()),
            new(ClaimTypes.Name, "Alex Chen"),
            new(ClaimTypes.Email, "alex.chen@example.test"),
            new(ClaimTypes.Role, "user")
        };
        if (isAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "admin"));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public sealed class AuthorizationProblemResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _fallback = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        Microsoft.AspNetCore.Authorization.AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
        {
            await Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication required",
                detail: "A valid access token is required to use this endpoint.")
                .ExecuteAsync(context);
            return;
        }

        if (authorizeResult.Forbidden)
        {
            await Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Admin access required",
                detail: "Switch to the admin role to manage events.")
                .ExecuteAsync(context);
            return;
        }

        await _fallback.HandleAsync(next, context, policy, authorizeResult);
    }
}
