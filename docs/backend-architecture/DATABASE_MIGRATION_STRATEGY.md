# CoachMate database migration strategy

> **Earlier baseline.** The current phased migration and safety plan is [08_MIGRATION_PLAN.md](08_MIGRATION_PLAN.md). No migration is authorized or created by either design document.

## Scope and environments

Sprint 1's first EF Core migration creates only the seven tables in the Identity/Profile scope of `DATABASE_DESIGN.md`: `users`, `refresh_sessions`, `student_profiles`, `coach_profiles`, `organizer_profiles`, `coach_applications` and `audit_logs`. The migration is additive and must include named constraints/indexes from `DATABASE_CONSTRAINTS.md`. Do not create later course, payment or tournament tables early.

Use PostgreSQL with the Npgsql EF Core provider. Map to explicit snake_case names in EF configuration. Use separate databases and credentials for local development, automated tests, staging and production. No connection string, password, signing key or bootstrap credential belongs in source control or a committed compose file.

## Migration lifecycle

1. Add a source-controlled EF migration with a timestamped descriptive name such as `20261030090000_InitialIdentity` (use the actual generation time when created).
2. Review the generated `Up` and `Down` operations and generated SQL. Confirm UUID, `timestamptz`, partial indexes, FK delete behavior, named checks and constraints match the design.
3. Apply migrations to a fresh local PostgreSQL database and a fresh integration-test database. Verify the migration history and inspect schema/constraints.
4. Deploy the application artifact and migration artifact together. Production migrations run as an explicit, single-owner deployment job/CLI step with the intended connection, not concurrently from every web replica at application startup.
5. Confirm migration success and application health before routing traffic. Keep rollback/forward-fix instructions with the release.

Production startup must not silently mutate schema. Migration execution is disabled in normal web-host startup. If migration fails, stop the deployment, retain the error and correlation/release context, and restore service using an approved forward fix or tested backup recovery.

## Reversibility and data safety

- `Down` is useful for empty local/test databases and reversible additive changes, but production rollback must not drop a table or discard user data.
- Prefer expand/migrate/contract for any later breaking change: add compatible nullable/new structure, deploy dual-compatible code, backfill with a resumable job, verify, then remove obsolete structure in a separate release after a backup and explicit review.
- Never alter identity, application decision, audit, payment or financial history destructively. Preserve rejected Coach applications and audit evidence.
- Before production schema changes, take a database backup and confirm restore procedure against a separate database. Define backup retention and RPO/RTO with the deployment owner before launch.
- Backfills must be batched, idempotent and observable. Record progress outside sensitive payloads and provide a retry plan.

## Seed and Admin bootstrap

Do not seed a default Admin email/password. Bootstrap the first Admin with a one-time, explicitly invoked operational command using credentials supplied from a protected environment/secret manager. The command must validate normalized email, use the standard password hasher, create an audit event, refuse to replace an existing Admin, and exit without printing secrets. Do not expose an unauthenticated bootstrap HTTP endpoint. Disable or make the operation fail closed once initial setup is complete. Demo seed data may exist only in an explicitly non-production environment and must use nonfunctional credentials clearly separated from production.

## Local development and tests

Local development targets the native PostgreSQL service described in the current project environment. Docker is not required. Integration tests use a separately provisioned test database; never target `coachmate_dev` with a reset/cleanup operation.

Integration tests use a dedicated PostgreSQL database, apply migrations before tests, and clean up only test-owned data. Tests cover fresh migration, constraints, registration atomicity, Coach approval/rejection transaction outcomes, Organizer grant, refresh rotation/reuse, concurrency conflicts and audit creation. Unit tests may use an in-memory substitute only for logic that does not depend on PostgreSQL semantics; partial indexes and transaction behavior require PostgreSQL integration tests.

## Observability and operational checks

Record migration version and elapsed time in deployment logs. Never log connection strings, passwords, tokens or raw personal payloads. Alert on failed migration, database connection exhaustion, repeated refresh-token reuse and failed transaction retries. Verify the database's UTC behavior and connection TLS settings in deployed environments.
