# CoachMate Backend — Cấu trúc solution

## 1. Cây thư mục đề xuất

```text
CoachMate.Backend/
├─ CoachMate.Backend.sln
├─ Directory.Build.props
├─ Directory.Packages.props
├─ src/
│  ├─ CoachMate.API/
│  │  ├─ Controllers/v1/
│  │  ├─ Contracts/
│  │  ├─ Middleware/
│  │  ├─ Authorization/
│  │  ├─ Configuration/
│  │  └─ Program.cs
│  ├─ CoachMate.Application/
│  │  ├─ Abstractions/
│  │  ├─ Common/
│  │  └─ Modules/
│  │     ├─ Identity/{Commands,Queries,DTOs,Validators}
│  │     ├─ Courses/{Commands,Queries,DTOs,Validators}
│  │     ├─ Payments/{Commands,Queries,DTOs,Validators}
│  │     ├─ Tournaments/{Commands,Queries,DTOs,Validators}
│  │     ├─ Competition/{Commands,Queries,DTOs,Validators}
│  │     ├─ Finance/{Commands,Queries,DTOs,Validators}
│  │     ├─ Notifications/{Commands,Queries,DTOs,Validators}
│  │     └─ AiSupport/{Queries,DTOs}
│  ├─ CoachMate.Domain/
│  │  ├─ Common/
│  │  └─ Modules/{Identity,Courses,Payments,Tournaments,Competition,Finance,Notifications}
│  └─ CoachMate.Infrastructure/
│     ├─ Persistence/{Configurations,Interceptors,Migrations}
│     ├─ Identity/
│     ├─ Payments/
│     ├─ Notifications/
│     ├─ Email/
│     └─ BackgroundJobs/
└─ tests/
   ├─ CoachMate.UnitTests/
   └─ CoachMate.IntegrationTests/
```

Folder layout is a starting point, not a reason to create one class/project for every noun. Add module folders only when use cases exist. Keep provider-specific adapters in Infrastructure.

## 2. Project responsibilities

### `CoachMate.Domain`

- Aggregate roots/entities, IDs, enums and domain invariants.
- Value objects only where they make invalid states harder to represent, for example `MoneyVnd`, `EmailAddress`, `ScoreLine` and `TimeRange`.
- Domain services only when a rule spans aggregates and is still pure domain logic.
- Domain events only for meaningful committed facts; no event bus framework in the Domain.
- No HTTP, EF Core, Npgsql, JWT, Serilog or external SDK references.

### `CoachMate.Application`

- Explicit use cases/handlers and read queries, input/output DTOs and stable application error codes.
- FluentValidation validators called by an async request pipeline before handler execution. Database-dependent uniqueness is still enforced by PostgreSQL.
- Authorization requirements or policy inputs for ownership checks; no trust in client-provided actor IDs/roles.
- Narrow ports: `IApplicationDbContext`/transaction unit where useful, `IClock`, `ITokenIssuer`, `IPasswordHasher`, `IRefreshTokenGenerator`, `IEmailSender`, `IPaymentGateway`, `IOutbox` and file storage only when a module needs them.
- Do not expose a generic CRUD repository for every entity. Use EF Core through one persistence abstraction for aggregate queries/transactions; use focused query services only when read-model SQL is materially different.

### `CoachMate.Infrastructure`

- Single initial `AppDbContext`, EF entity configurations, migrations and PostgreSQL-specific indexes/triggers.
- Implement application ports for clock-independent infrastructure, password hashing, JWT creation/validation, refresh-token hashing, providers, outbox and email.
- Keep provider webhook signature verification and provider mapping here; use Application commands for accepted events.
- No controller/request DTO dependency.

### `CoachMate.API`

- Controllers with `/api/v1` route group, binding/response mapping, authentication and resource authorization policies.
- Composition root, configuration validation, CORS, rate limits, ProblemDetails, correlation ID, OpenAPI, health checks and middleware order.
- Controllers remain thin; no EF queries or business state transitions inline.
- Swagger is development-only unless explicitly protected in another environment.

### Test projects

- `CoachMate.UnitTests`: Domain invariants and Application handlers with controlled ports/fakes.
- `CoachMate.IntegrationTests`: real PostgreSQL 18-compatible test database, migrations, constraints, transaction rollback and concurrency. API tests exercise auth/claims/authorization over `WebApplicationFactory` where feasible.
- Tests must use test-only credentials/database and never point to `coachmate_dev`.

## 3. Dependency rules

```text
CoachMate.Domain       ← referenced by Application and Infrastructure
CoachMate.Application  ← referenced by Infrastructure and API
CoachMate.Infrastructure ← referenced by API (composition only)
CoachMate.API          ← executable host; referenced by API integration tests
```

Allowed references:

| From | May reference | Must not reference |
|---|---|---|
| Domain | BCL and domain-only packages | Application, Infrastructure, API, EF Core/provider, HTTP |
| Application | Domain, validation/DI abstractions needed by use cases | API, Infrastructure concrete types, provider SDKs |
| Infrastructure | Application, Domain, EF/Npgsql/provider SDKs | API controllers/contracts |
| API | Application and Infrastructure composition root | Direct module data/business internals beyond API contracts |

If an `IApplicationDbContext` uses `DbSet` types, that is an intentional EF abstraction trade-off and requires Application's EF Core dependency; prefer this only when it materially reduces needless repository boilerplate. The alternative is module-specific persistence ports. Do not mix both patterns arbitrarily. The recommended first implementation uses module-specific query/transaction ports for auth and review workflows, and `AppDbContext` remains Infrastructure-only.

## 4. HTTP and application conventions

- Use controllers consistently for explicit request/response contracts, filters and OpenAPI metadata.
- Use URL version prefix `/api/v1`; version 2 is a new route group. Avoid adding a versioning package until multiple API versions need negotiation/lifecycle.
- Use async cancellation-aware handlers; never block on async database/provider calls.
- Parse actor from claims. Pass authenticated actor ID into use case command context, never DTO body.
- Return `201 Created` for new resources, `200` for reads/actions with a body, `204` for idempotent no-content revoke when appropriate, `400` validation, `401` unauthenticated, `403` unauthorized, `404` missing/hidden, `409` state/uniqueness/concurrency, `429` rate limited, `503` dependency outage.
- Return RFC 9457 `ProblemDetails` with stable `code`, `traceId` and field errors. Never include SQL constraint text or stack trace.

## 5. Configuration boundaries

- `appsettings.json`: non-secret defaults only (logging, token lifetime, issuer identifiers where non-sensitive, paging bounds, rate-limit policy).
- User Secrets: local database password and signing key for development.
- Environment/secret manager: deployment credentials. Validate required settings on startup without echoing values.
- Separate API runtime role from migration/admin operational role when database provisioning allows it; runtime role should not own schema or extension install privileges.
- Never put `coachmate_dev` password in source, launch settings committed to Git, test output or report.

## 6. Package guidance

Use aligned EF Core/Npgsql 10.x packages, ASP.NET Core JWT bearer support, FluentValidation core + DI scanning, Serilog hosting/configuration, Swashbuckle/OpenAPI tooling and xUnit. Pin compatible stable versions during implementation. Do not install mediator, repository, mapping or background-job frameworks until a concrete requirement justifies them.
