# Event Planner backend agent guidance

## Scope and sources of truth

- This repository owns the authoritative ASP.NET Core API, domain/application
  behavior, persistence adapters, and background processing.
- Canonical product specifications live in the sibling frontend repository at
  `../gig-planner-fe/specs/`. Read its `README.md`, the relevant roadmap phase,
  traceability IDs, permission matrix, and linked detailed specs before
  implementing a slice.
- If the canonical specs are unavailable, do not invent conflicting product
  behavior. Locate the agreed source or ask for direction.
- The detailed specs control behavior; the roadmap controls implementation
  order. Record an intentional decision change in the canonical spec first.

## Architecture boundaries

- Evolve toward the modular-monolith projects described in
  `../gig-planner-fe/specs/runtime-operations-and-quality.md`: API,
  Application, Domain, Infrastructure, Worker, and Contracts.
- Keep dependencies pointed inward: HTTP transport -> application use case ->
  domain policy/model -> capability-specific port -> infrastructure adapter.
- Do not expose EF Core `DbSet`, `IQueryable`, tracked entities, provider types,
  or generic repositories outside infrastructure.
- Application use cases own authorization orchestration and transaction scope.
  Domain rules must not depend on HTTP, EF Core, frontend code, MCP, or an
  identity-provider SDK.
- Remain a modular monolith until operational evidence justifies extraction.
  Use explicit capability interfaces and versioned contracts; do not introduce
  distributed transactions or a broker preemptively.

## Security and tenancy

- The API is authoritative for authentication context, tenant isolation,
  authorization, validation, state transitions, concurrency, idempotency, and
  audit records.
- Every tenant-owned record and repository operation has explicit tenant
  context. Never use a client-supplied tenant ID as proof of access.
- Enforce tenant isolation through authorization, repository scoping,
  relationships/constraints, and mandatory negative tests. EF query filters may
  add defense in depth but cannot be the only boundary.
- Resolve application roles and memberships from application data. Never trust
  arbitrary frontend roles, tenant headers, email domains, or integration
  claims.
- Platform administrators act under their own identity and cannot impersonate
  users. Their cross-tenant mutations are audited.
- Never log or commit tokens, API-key secrets, invitation links, signing keys,
  connection credentials, or unnecessary personal/catalogue content.

## Contracts, persistence, and reliability

- The .NET API owns OpenAPI. Contract changes must update generated OpenAPI,
  contract tests, the checked-in frontend snapshot, and generated frontend
  client as one coordinated change.
- Use capability-specific repository/service ports and the smallest transaction
  that preserves state, invariants, concurrency, idempotency, audit, and outbox
  consistency.
- SQLite is the initial provider; PostgreSQL is the first production target.
  Avoid provider-specific assumptions outside infrastructure.
- Slow, delayed, and external work runs after commit through the transactional
  outbox. Handlers must be idempotent, retryable, observable, and replayable.
- Human admin calls may publish according to their role. Integration/MCP
  credentials can only create proposals requiring human approval.
- Emit OpenTelemetry-compatible structured logs, metrics, and traces without
  leaking sensitive values.

## Working method

- Implement complete vertical use cases rather than constructing every layer in
  isolation.
- Before editing for a phase, read the entire corresponding execution plan under
  `../gig-planner-fe/specs/execution/`, including every referenced prerequisite.
  Create it there first if it does not exist, with applicable traceability IDs
  and completion checks.
- Preserve unrelated working-tree changes. Inspect status before editing and
  stage only files belonging to the requested change.
- Use `rg`/`rg --files` for search and `apply_patch` for authored edits. Let .NET
  generators and formatters perform mechanical output changes.

## Commands and verification

Run from this repository root:

```text
dotnet restore
dotnet build GigPlanner.slnx
dotnet test GigPlanner.slnx
dotnet run --project src/GigPlanner.Api
```

Use the frontend's `npm run api:check` after coordinated contract changes. Add
and document Worker commands when that project is introduced.

For each affected capability, test successful behavior, validation,
unauthenticated access, insufficient role, stale membership, suspended tenant,
cross-tenant identifiers/relationships, concurrency, and retry/idempotency where
applicable. Run the full solution tests and build before declaring completion.

## Definition of done

- Behavior and permissions match the canonical specs and traceability IDs.
- Transaction and failure behavior is explicit and tested.
- Tenant-isolation negative tests pass for every affected resource and query.
- OpenAPI and frontend generated clients are current when contracts changed.
- Build and relevant unit/integration/contract tests pass.
- The final diff is reviewed for boundary violations, unsafe error detail,
  secret leakage, provider coupling, unrelated edits, and missing audit or
  telemetry behavior.
