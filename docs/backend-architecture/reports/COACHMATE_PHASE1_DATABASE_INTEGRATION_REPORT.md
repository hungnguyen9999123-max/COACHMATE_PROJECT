# CoachMate Phase 1 – Database integration report

## Scope and safety

- Implemented an ASP.NET Core .NET 10 backend and EF Core model for the existing `coachmate_dev` database.
- No `CREATE DATABASE`, schema DDL, migration, `EnsureCreated`, seed, `DROP`, or `TRUNCATE` operation was run.
- No frontend files were changed. No database credentials are stored in the repository.
- The MySQL schema inventory was collected from read-only `information_schema` metadata and is stored at `docs/backend-architecture/mysql_schema_audit.csv`.

## Schema comparison

The existing database has 32 InnoDB tables, all matching the table names in the architecture data model. The observed server is MySQL 8.0.44, while the requested target stated MySQL 8.4 LTS. This version difference should be reconciled before deployment.

| Area | Approved architecture documents | Existing `coachmate_dev` | Implementation decision |
|---|---|---|---|
| Database engine | PostgreSQL 18 / Npgsql | MySQL 8.0.44 | Current task explicitly requests MySQL; implementation uses MySQL Connector/NET. Architecture docs are not silently rewritten. |
| UUID | PostgreSQL `uuid` | `char(36)` | Entity identifiers use `Guid` with provider mapping to the existing `char(36)` columns. |
| Date/time | PostgreSQL `timestamptz` | `datetime(6)` | Entities map `datetime(6)` to `DateTime`; no timezone conversion is assumed. |
| JSON | PostgreSQL `jsonb` | MySQL `json` | JSON columns are represented as strings with the existing MySQL column type specified in Fluent API. |
| Array data | PostgreSQL array types are present in the design (for example specialty codes) | `coach_profiles.specialty_codes` is MySQL `json` | Mapped to JSON string; application serialization policy remains a future domain concern. |
| Conditional uniqueness | PostgreSQL partial unique indexes | MySQL generated stored columns plus unique indexes, including nullable helper columns such as `pending_user_id` | Generated columns and the unique indexes are mapped as existing database objects. No replacement index is created. |
| Money | Integer/VND values in design | Existing monetary values are `BIGINT` | Mapped to `long`; no calculations or schema changes were introduced. |
| Charset/collation | PostgreSQL collation behavior | `utf8mb4_0900_ai_ci` | Existing schema collation remains unchanged. |

The current model contains all 32 tables and their columns, primary keys, indexes, and foreign-key relationships, including the composite relationships on `matches`, `scoring_rules`, and `tournament_registration_members`. Check constraints remain enforced by the existing database. The metadata export records their names but not expressions, so this phase does not recreate or alter those constraints.

## Implementation

- Local environment configuration: `CoachMate.Backend/.env` now contains the verified connection string and is ignored by Git. Development startup loads it through `LocalEnvironmentConfiguration`; command-line/process environment configuration has higher priority. `.env.example` contains placeholders only. Build, 2/2 model tests and the full read-only database verification passed after adding this configuration. The secret file is not copied to publish output.

- `ApplicationDbContext` exposes all 32 entity sets.
- Fluent API mappings are generated from the checked-in read-only schema inventory; rerun `tools/Generate-MySqlModel.ps1` only after updating that inventory from the authoritative database.
- Connection string key: `ConnectionStrings:CoachMateDb`, accepted from .NET User Secrets or `ConnectionStrings__CoachMateDb` environment variable.
- `/health/live` reports process liveness; `/health/ready` calls `Database.CanConnectAsync` and does not return connection details.
- No migrations or schema creation APIs are referenced.
- `MySql.EntityFrameworkCore` 10.0.12 is used because it supports EF Core 10. Pomelo's current provider line supports EF Core 9 and earlier, so it was not selected for this .NET 10 solution.

## Verification results

- MySQL/DBeaver: `coachmate_dev` and its 32 tables are visible in the existing DBeaver connection; schema metadata was readable. The observed server version is 8.0.44.
- Runtime application connection: **passed**, using the user's local User Secrets against `coachmate_dev`, MySQL 8.0.44. A trailing space in the saved username (`root `) caused error 1045; trimming the username fixed authentication without changing the password.
- Live reads: **passed for all 32 mapped tables**, using `AsNoTracking().Take(1)`. Row contents were not printed. Empty tables only validate SQL/column access, not conversion of populated row values.
- Foreign-key JOIN: **passed**, `student_profiles` joined to `users`; the sample query returned 0 rows, so populated relationship behavior remains untested.
- Read-only transaction: **passed**, BEGIN / ROLLBACK; no data or schema writes.
- Database health check: **passed**. HTTP `/health/live` and `/health/ready` both returned **200 Healthy** on `http://127.0.0.1:5080`.
- Verification command: **exit 0**, `VERIFICATION PASSED: no data or schema changes were performed.`
- In-memory EF model tests: **2 passed** (32 table model and composite foreign-key mapping).
- Secret setup regression: **passed on Windows PowerShell 5.1 and PowerShell 7**, using mocked input and secret storage; covers username whitespace, special characters and UTF-8 input.
- Backend build: **passed**, 0 warnings, 0 errors.
- Frontend tests/build: not run; frontend was outside this phase.

## Files added or changed

- `CoachMate.Backend/` – .NET solution, four architecture projects, integration test project, API health endpoints, configuration, and setup instructions.
- `docs/backend-architecture/mysql_schema_audit.csv` – schema metadata inventory; contains no application data or credentials.
- `docs/backend-architecture/reports/COACHMATE_PHASE1_DATABASE_INTEGRATION_REPORT.md` – this report.

## Remaining limitations

The database connectivity and read-only verification prerequisites now pass. The observed server is still 8.0.44 rather than the requested 8.4 LTS; no server upgrade was performed. This phase does not certify database writes, populated data conversions, check-constraint expression equivalence, or every provider-specific schema detail. No migration/DDL comparison was used to claim exact schema equivalence.
