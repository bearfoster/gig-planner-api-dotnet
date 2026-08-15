# Gig Planner backend — Phase 0B foundation

ASP.NET Core 10 modular-monolith backend for the existing Sydney Gig Planner frontend. Phase 0B preserves the current `/api/v1` HTTP compatibility surface while establishing tenant-aware persistence, backend-owned OpenAPI, an idle Worker host, and OpenTelemetry-compatible instrumentation. It intentionally does not add Phase 1 login, membership, tenant switching, or tenant-scoped routes.

## Prerequisites and verification

Use .NET SDK 10.0.300 or a later patch in that feature band.

```bash
dotnet tool restore
dotnet restore
dotnet build GigPlanner.slnx
dotnet test GigPlanner.slnx
```

The solution contains Domain, Contracts, Application, Infrastructure, API, and Worker projects plus application, persistence, architecture, integration, and contract tests. Warnings and NuGet vulnerability audit findings fail the build.

## Run the API and Worker

```bash
dotnet run --project src/GigPlanner.Api
dotnet run --project src/GigPlanner.Worker
```

The API listens on `http://localhost:5090` when launch settings are enabled. It exposes `/health`, `/openapi/v1.json`, and the unchanged `/api/v1` routes. The Worker is independently buildable and starts as an idle process with health-check and telemetry composition; no Phase 3 outbox handlers are registered.

The default SQLite connection is `Data Source=gig-planner.db`. API startup applies EF migrations and then verifies the deterministic seed. A pre-Phase-0B SQLite database is rebuilt transactionally into the tenant-aware schema, preserving existing IDs and rows and assigning them to the stable Sydney tenant (`77777777-7777-4777-8777-777777777777`). Clean databases contain one tenant, six artists, five venues, twelve events, and the existing demo user.

SQLite is the only migration path verified in Phase 0B. Provider selection remains isolated in Infrastructure so PostgreSQL migrations and integration tests can be added in Phase 6; this repository does not yet claim production PostgreSQL support.

## OpenAPI export and frontend handoff

The backend-owned contract is [openapi/gig-planner-v1.json](openapi/gig-planner-v1.json). Export it reproducibly with:

```bash
./scripts/export-openapi.sh
./scripts/export-openapi.sh --check
```

The export uses ASP.NET Core's build-time document generator and does not start a database. Running it twice must produce no diff. At the Phase 0 integration checkpoint, copy this exact file to the frontend's configured OpenAPI snapshot location, then run `npm run api:generate` and `npm run api:check` in `../gig-planner-fe`. Phase 0B itself does not edit frontend files.

## Boundaries and tenancy foundation

```text
GigPlanner.Api -> GigPlanner.Application -> GigPlanner.Domain
       |                    ^
       +-> GigPlanner.Contracts
       +-> GigPlanner.Infrastructure -> Application + Domain

GigPlanner.Worker -> GigPlanner.Infrastructure
```

API transport depends on application services, never on EF Core. Application ports are capability-specific and require explicit tenant context; they do not expose `DbSet`, `IQueryable`, tracked provider types, or a generic repository. `IUnitOfWork` provides explicit local transaction composition. Tenant-owned catalogue, favourite, and plan-entry rows carry immutable `TenantId` values, and composite foreign keys prevent cross-tenant relationships.

The existing routes temporarily select the seeded Sydney tenant inside the application compatibility adapter. That is not an authorization mechanism and must be replaced by Phase 1 actor/membership orchestration when tenant-scoped routes are introduced.

## Authentication and telemetry

Development-header and JWT behavior remain unchanged. Development requests use the seeded Alex Chen identity, and `X-Mock-Role: admin` enables event writes. The mode is local compatibility only.

API and Worker register vendor-neutral OpenTelemetry logs, traces, and metrics with service resources. Application use cases emit activities and a safe operation counter; HTTP/runtime instrumentation is enabled where applicable. No exporter endpoint or secret is committed. Structured logs avoid request bodies, catalogue content, tokens, and credential values.
