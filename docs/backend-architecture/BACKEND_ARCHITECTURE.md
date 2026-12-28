# Backend Architecture

> **Phase 0 audit notes.** The canonical Phase 1 architecture and project structure are [00_BACKEND_ARCHITECTURE_OVERVIEW.md](00_BACKEND_ARCHITECTURE_OVERVIEW.md) and [01_SOLUTION_STRUCTURE.md](01_SOLUTION_STRUCTURE.md).

## Target

ASP.NET Core Web API on .NET 10, C#, native PostgreSQL 18, EF Core 10, JWT access tokens and rotating refresh tokens, FluentValidation, Serilog, Swagger/OpenAPI and xUnit. Use a modular monolith. Docker/Compose is not required by the current Phase 1 local-development target. SignalR/Hangfire are conditional integrations, not baseline dependencies.

## Solution shape

```text
CoachMate.Backend/
  src/
    CoachMate.API/
      Controllers/  Middleware/  Authorization/  Contracts/  Program.cs
    CoachMate.Domain/
      Identity/  Courses/  Enrollments/  Payments/  Tournaments/  Shared/
    CoachMate.Application/
      Identity/  Courses/  Enrollments/  Payments/  Tournaments/
      AI/  Notifications/  Admin/  Common/
    CoachMate.Infrastructure/
      Persistence/  Authentication/  Payments/  FileStorage/
      Notifications/  Observability/  Jobs/
  tests/
    CoachMate.UnitTests/
    CoachMate.IntegrationTests/
```

## Dependency direction

`API -> Application -> Domain`. `Infrastructure -> Application abstractions + Domain`. API composes Infrastructure implementations in DI. Domain has no EF, ASP.NET, provider SDK, or API dependency. Application handlers/services depend on explicit repository/query/clock/current-user/file/payment abstractions. Infrastructure implements these with EF Core, JWT, Cloudflare R2 and any approved gateway. Avoid generic repositories; use focused query/write services for each module. Keep core orchestration in application services, rules/invariants in domain methods.

## Module ownership

| Module | Owns | Main services/aggregates |
|---|---|---|
| Identity | Credentials, account status, roles, refresh sessions | `AuthService`, `User`, `RefreshSession`, policies |
| Profiles | Student/Coach/Organizer profile data | `StudentProfile`, `CoachProfile`, ownership queries |
| Courses | Catalog, content, moderation and coach ownership | `Course`, `CourseService`, search/query service |
| Enrollments | Capacity reservation and student course membership | `Enrollment`, `EnrollmentService`, concurrency check |
| Payments | Order/payment state and gateway adapter | `Payment`, `PaymentService`, provider webhook verifier |
| Tournaments | Event setup, entries, bracket, resources, match results | `Tournament`, `TournamentRegistration`, `Bracket`, `Match` |
| Finance | Existing calculations, immutable transaction snapshots and reports | `FinanceCalculator`, reporting queries; accounting ledger only after policy approval |
| AI | Existing deterministic calculations and explanations | `AssistantService`, `RecommendationService`, `ForecastService`, `PairingService`, `EloPredictionService` |
| Notifications | Persisted in-app message/read state; optional delivery | `Notification`, event handlers; SignalR adapter if needed |
| Admin | Moderation, account administration, configuration and audit views | Admin application handlers and policies |

Modules share IDs and application contracts, not each other's EF `DbContext` internals. One PostgreSQL database/DbContext can start the project, with module schema/table naming and dependency rules enforced in code. Split schemas only if operationally helpful.

## Request handling

Controllers bind versioned DTOs and return standard HTTP. FluentValidation validates transport shape. Application services recheck ownership, state transitions, deduplication, concurrency and related business rules. Domain objects enforce local invariants. Infrastructure persists in one EF transaction. Map known application errors to `ProblemDetails` with stable error codes; unexpected errors receive a correlation ID and do not leak stack/SQL details.

## Authentication and authorization

- Short-lived signed JWT access token; validate issuer, audience, signature, expiration and key rotation.
- Refresh token is opaque, high entropy and stored hashed. Rotate on every use, detect reuse, revoke token family on compromise.
- Store user/role IDs in claims. Determine role from validated claims; ignore role fields sent by frontend.
- Policies include Student, Coach, Organizer and Admin capabilities. Resource checks must prove the coach owns a course, organizer owns/is assigned to a tournament, and student owns an enrollment/payment/profile.
- Admin account suspension and profile state are separate from role assignment. Do not allow a suspended account's existing access token to bypass current status checks.

## Persistence and transactions

Use DbContext per request/unit of work and explicit transactions around enrollment/payment intent, tournament entry/payment intent, bracket creation, score/winner advancement and resource scheduling. Add concurrency token to courses, registrations, matches and settings. Use query projections/pagination instead of returning full object graphs. Do not expose EF entities directly.

## DTOs and validators

DTOs are explicit and versioned. Never accept server-owned `userId`, role, payment status, commission, winner ID or audit actor from untrusted clients where they can be derived. Validators include title/name limits, phone/email format, positive/ordered capacities, valid future dates/deadlines as policy requires, nonnegative integer VND, allowed enums, query length/page cap, and doubles partner validation. Authorization and state checks remain separate from DTO validation.

## Infrastructure integrations

| Integration | Proposed adapter | Decision |
|---|---|---|
| PostgreSQL / EF Core | `CoachMateDbContext`, configurations, migrations, focused query services | Core target, but no migration in this task |
| JWT | Token issuer and claims principal factory | Core target after auth policy decision |
| Cloudflare R2 | Private object-store adapter, short-lived signed upload/download URLs | Only for actual image upload requirements; current UI mostly has URLs/seed images |
| Payment gateway | Provider-specific adapter and webhook verifier | Future; provider and payment lifecycle are unresolved |
| SignalR | Authorized per-user notification channel | Add only if live delivery is a requirement; polling/inbox works for initial release |
| Hangfire | Durable recurring jobs | Add only for renewal/expiry/notification schedules requiring durable jobs; current flows do not require it |
| Serilog | Structured request, audit correlation and operational logs | Core observability; redact tokens, contact details and prompts |

## File storage

Store object key and safe metadata, not base64 image bytes in PostgreSQL. Upload service validates file signature/type/size, generates a random key and scans content if required by deployment policy. Use private R2 bucket and signed URLs. Current seed `coverImageUrl` is a string; migration may need URL-to-object-key mapping.

## Background processing and notifications

Do not add Hangfire solely because it is in target technologies. A notification inbox can initially be written in the same transaction/outbox as a business event. If asynchronous work is introduced, use an outbox table and worker so event delivery survives process failure. SignalR sends only a hint; clients reload persisted notifications. Email/SMS/push are not current UI requirements.

## Logging and API versioning

Use structured logs with request/correlation ID, route template, actor ID, duration and outcome. Keep business audit events separate from operational logs. Version routes under `/api/v1`. Swagger should document bearer auth, validation, permissions, pagination and ProblemDetails examples. Health endpoints expose liveness and dependency readiness separately.

## Testing architecture

- Domain/application unit tests for parity with existing TypeScript fixtures and invariants.
- API integration tests with PostgreSQL test container or isolated database for authorization, constraints, transactions, concurrency and migration behavior.
- Provider adapter tests for payment signature/idempotency and R2 presigned uploads.
- Contract tests for frontend DTOs and API schemas.
- Security tests that Student/Coach/Organizer cannot read/write another user's resource by guessing IDs.
- Full details and sequence are in `IMPLEMENTATION_ROADMAP.md`.
