# CoachMate Backend — Migration Plan (Phase 1 design only)

**No migration is generated or run by this document.** Schema changes begin only after architecture/ERD approval, a verified PostgreSQL connection and confirmation of the exact target database.

## 1. Preconditions and safe target verification

Before any `dotnet ef database update`:

1. Confirm .NET SDK and EF CLI/provider versions align at EF Core/Npgsql 10.x.
2. Verify PostgreSQL 18 server accepts a connection. Never infer it is running from installed files alone.
3. Connect using a local secret (User Secrets/environment); do not paste a password into commands, reports or Git.
4. Print safe connection identity from the same connection: `current_database()`, `current_user`, `inet_server_addr()`, `inet_server_port()`, `server_version`. Assert `current_database() = 'coachmate_dev'` for dev application only; abort on any unexpected name or prod-like environment.
5. Inspect existing schemas, tables, extensions, roles, migrations and row counts read-only. Capture a backup/restore plan before modifying a database with existing objects.
6. Confirm dev runtime role and migration role. Do not use a superuser as API runtime. `btree_gist` availability/extension privileges must be resolved before scheduling exclusion constraints.
7. Use a dedicated test DB separate from `coachmate_dev`; never run test cleanup against the dev DB.

If connection identity or database existence cannot be verified, stop. Do not create, drop, rename or reinitialize `coachmate_dev` implicitly.

## 2. Proposed migration order

Migration names are created from actual generation timestamps and include explicit module/version. Do not reserve the example timestamp as a literal migration name.

| Order | Scope | Tables |
|---:|---|---|
| 0 | EF history/schema convention only | EF migration history; no CoachMate business tables |
| 1 | Identity baseline (Sprint 1) | `users`, `refresh_sessions`, `student_profiles`, `coach_profiles`, `organizer_profiles`, `coach_applications`, `audit_logs` |
| 2 | Reliable write foundation + policies | `notifications`, `outbox_messages`, `idempotency_records`, `system_settings`, `cancellation_policies`, `commission_rules`, `coach_pro_subscriptions` |
| 3 | Course catalog and enrollment | `courses`, `course_sessions`, `course_enrollments`, `course_reviews` |
| 4 | Tournament entries | `tournaments`, `tournament_categories`, `tournament_registrations`, `tournament_registration_members` |
| 5 | Provider-neutral payment/refund | `payment_transactions`, `payment_webhook_events`, `refunds` |
| 6 | Competition operations | `scoring_rules`, `courts`, `referees`, `matches`, `match_sets` |
| 7 | Finance settlement | `payouts`, `financial_transactions` |

The full target is 32 tables. Sprint 1 implementation must create only the seven Identity/Profile tables; later migration groups are roadmap, not permission to expand Sprint 1. No AI interaction/usage tables in this target because AI remains deterministic/advisory and no usage billing is selected.

## 3. Migration authoring and review

- Map explicit snake_case names and types; avoid relying on naming-convention side effects.
- Configure UUID generation, `timestamptz`, `bytea`, `inet`, JSONB and VND `BIGINT` explicitly.
- Generate migration from reviewed EF model. Inspect `Up`, `Down`, `dotnet ef migrations script`, and provider SQL before approval.
- Name unique/check/FK/index constraints consistently with `02_DATABASE_DESIGN.md` and DBML.
- Express partial unique indexes, `num_nonnulls` checks, deferred constraint triggers, exclusion constraints, immutable ledger triggers and relevant extensions in explicit migration SQL. Review down SQL; do not silently omit DB-only invariants because EF model snapshot cannot represent them fully.
- Add migration tests that apply from empty DB and inspect actual PostgreSQL catalogs/constraint definitions. Then test an upgrade from the preceding released schema.
- Keep schema/application rollout compatible. Use expand/backfill/contract for later destructive changes.

## 4. Transaction and migration operations

- EF migrations apply under an explicit operator/CI job with one migration runner, not on each API startup.
- Acquire an advisory lock or deployment single-runner lock to prevent concurrent migration.
- Apply schema and trigger/index work in transaction where PostgreSQL supports it. Concurrent index creation may require a non-transactional operation and a separate planned deployment step.
- Do not auto-seed production accounts. Initial Admin is provisioned through a one-time protected operator command after schema approval; no default password/API bootstrap endpoint.
- After migration, query expected table/column/index/FK/check/trigger catalogs and compare migration history. Run health checks and read-only smoke queries before enabling traffic.

## 5. Rollback and data protection

- Development/test DB can be recreated only by a clearly named, explicitly invoked disposable-test operation after checking DB identity.
- Production rollback does not use `Down` to drop/corrupt populated identity/payment/financial tables. Use forward-fix or restore a tested backup with coordinated application version rollback.
- Back up any pre-existing local `coachmate_dev` before adding schema. Never drop or overwrite it based on an assumption that it is empty.
- Audit, registrations, payments/refunds, match outcomes and ledger rows are history; use status/correction records, never cascaded deletes.

## 6. Deployment configuration

Use appsettings for non-secret defaults, User Secrets for local development and deployment secret manager/environment variables elsewhere. Keep connection strings out of docs/reports. Runtime database role receives only required DML/sequence/function permissions; migration runner uses separate DDL privileges. RLS is not a substitute for application ownership authorization; if added, document session identity propagation and test it.
