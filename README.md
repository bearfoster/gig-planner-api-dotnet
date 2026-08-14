# Sydney Gig Planner API — .NET 10

ASP.NET Core 10 backend for the Sydney Gig Planner React application. It implements the frontend's existing `/api/v1` contract, persists the mock catalogue in SQLite, enforces authentication on personal endpoints, and restricts event writes to administrators.

## Run locally

Prerequisites: .NET SDK 10.0.300 or newer in the 10.0 feature band.

```bash
dotnet restore
dotnet run --project src/GigPlanner.Api
```

The API listens on `http://localhost:5090`, creates `gig-planner.db` on first launch, and seeds the six artists, five venues, twelve events, and demo user from the frontend mock. Useful endpoints:

- Health: `http://localhost:5090/health`
- OpenAPI JSON: `http://localhost:5090/openapi/v1.json`
- Events: `http://localhost:5090/api/v1/events`
- Artists (MVC controller): `http://localhost:5090/api/v1/artists`

Run the contract-focused integration suite with:

```bash
dotnet test
```

## Connect the React frontend

From `gig-planner-fe`:

```bash
VITE_ENABLE_MOCK_API=false \
VITE_API_BASE_URL=http://localhost:5090 \
npm run dev
```

`http://localhost:5173` is allowed by CORS by default. Add deployed frontend origins under `Cors:AllowedOrigins`.

## Authentication and authorization

The default `DevelopmentHeader` mode deliberately preserves the frontend's current development role switcher:

- Every request is authenticated as the seeded demo user, Alex Chen.
- `X-Mock-Role: user` receives the `user` role.
- `X-Mock-Role: admin` receives both `user` and `admin` roles.
- `/api/v1/me/**` requires an authenticated user.
- `POST`, `PUT`, and `DELETE` under `/api/v1/events` require `admin`.

This mode is for local integration only. Use standards-based JWT validation outside local development:

```bash
Authentication__Mode=JwtBearer \
Authentication__Authority=https://identity.example.com \
Authentication__Audience=gig-planner-api \
dotnet run --project src/GigPlanner.Api
```

JWTs must contain a GUID `sub`, a `name`, and one or more `role` claims. Authenticated users must be provisioned in the `Users` table; the initial database contains the demo user only. The API validates JWT signatures, issuer, audience, lifetime, and roles through ASP.NET Core's JWT bearer middleware.

## Database provider swap

Entities and feature code do not reference a database provider. Provider selection is isolated in `Infrastructure/DatabaseExtensions.cs`; the same `GigPlannerDbContext` model and entity configuration are used everywhere.

SQLite is the default:

```json
{
  "Database": { "Provider": "SQLite", "EnsureCreated": true },
  "ConnectionStrings": { "GigPlanner": "Data Source=gig-planner.db" }
}
```

SQL Server:

```bash
Database__Provider=SqlServer \
ConnectionStrings__GigPlanner='Server=localhost;Database=GigPlanner;User Id=sa;Password=...;TrustServerCertificate=true' \
dotnet run --project src/GigPlanner.Api
```

PostgreSQL:

```bash
Database__Provider=PostgreSQL \
ConnectionStrings__GigPlanner='Host=localhost;Database=gig_planner;Username=postgres;Password=...' \
dotnet run --project src/GigPlanner.Api
```

For this greenfield version, `EnsureCreated` builds the provider's schema from the shared EF model. That makes an empty database a configuration-only provider swap and avoids embedding SQLite-specific column types in a supposedly portable migration. For an existing managed schema, set `Database__EnsureCreated=false`. When schema evolution begins, keep provider-specific EF migration assemblies while retaining this shared model; migrations are database deployment artifacts, not entity concerns.

## Structure and boundaries

```text
HTTP Minimal API endpoint groups / MVC controllers
  -> application services or endpoint use cases
    -> contract DTOs and domain rules
      -> EF Core unit of work / shared model
        -> configured SQLite, SQL Server, or PostgreSQL provider
```

- `Domain` owns persistent entities and relationships.
- `Contracts` owns the JSON request and response boundary expected by React.
- `Features` owns application services and the Minimal API endpoint groups for events, venues, and personal APIs.
- `Features/Artists` owns the artist application-service boundary and EF-backed implementation.
- `Controllers` contains the thin MVC controller version of the artist APIs, running alongside the Minimal APIs for comparison.
- `Errors` centrally maps unexpected exceptions to safe, contract-shaped Problem Details responses.
- `Infrastructure` owns EF mapping, provider composition, initialization, and deterministic seed data.
- `Auth` owns development-header and JWT authentication plus Problem Details failures.

Each write is one EF Core unit-of-work transaction. Unique composite keys prevent duplicate favourites and duplicate event entries within a user's weekend plan. No asynchronous events or external side effects are needed in this version.
