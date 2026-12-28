# CoachMate Backend Sprint 1 — Phase 0 Re-audit

**Audit result:** .NET is ready for the ASP.NET Core Web API requirement. PostgreSQL and the API contract still need verification/decision before Phase 1. No CoachMate code or database was changed.

## Environment classifications

| Area | Status | Current-session evidence |
|---|---|---|
| .NET | **READY** | SDK 10.0.401; net10.0 Web API template creation, restore and build all exit 0. Build emitted one `NU1900` warning because NuGet vulnerability metadata at `api.nuget.org` could not be reached; no build errors. |
| PostgreSQL service | **READY** | User's pgAdmin attempt reached PostgreSQL on both `::1` and `127.0.0.1:5432`; server returned a PostgreSQL `FATAL` authentication response. This confirms a listening server, despite the earlier agent sandbox visibility failure. |
| PostgreSQL authentication | **BLOCKED** | pgAdmin reports `password authentication failed for user "postgres"` on both localhost address families. The configured credential is not accepted. No password was guessed, reset or exposed. |
| `coachmate_dev` existence | **NOT VERIFIED** | Authentication fails before a database catalog query can run. No DB was created or migrated. |
| API specification | **NEEDS DECISION** | Auth routes align. Several Coach/Admin paths differ between the proposed API document and the explicit Sprint 1 endpoint list, below. |

## .NET commands and exit codes

| Command | Exit | Result |
|---|---:|---|
| `dotnet --version` | 0 | `10.0.401` |
| `dotnet --list-sdks` | 0 | 8.0.428, 9.0.318, 10.0.300, 10.0.401 |
| `dotnet --list-runtimes` | 0 | Includes `Microsoft.NETCore.App 10.0.12` and `Microsoft.AspNetCore.App 10.0.12` |
| `dotnet new webapi -n CoachMateAgentVerify -f net10.0 -o "$env:TEMP\CoachMateAgentVerify"` | 0 | Template generated successfully. Its post-create restore also succeeded. |
| `dotnet restore` | 0 | Restore succeeded; warning `NU1900` because vulnerability metadata could not be fetched from NuGet. |
| `dotnet build --no-restore` | 0 | Build succeeded, 1 warning, 0 errors. |

The temporary verification project is no longer present after the checks and no repository source was changed. The previous workload-manifest failure did not reproduce for this ASP.NET Core project, so .NET is not classified blocked based on that earlier result.

## PostgreSQL re-check

- `Get-Service postgresql-x64-18`: this process reports no service by that name.
- `Test-NetConnection 127.0.0.1 -Port 5432`: `TcpTestSucceeded=False`.
- `Get-Process postgres`: no process visible in this process.
- `where.exe pg_isready`: executable is not on PATH.
- PostgreSQL 18 binary at `C:\Program Files\PostgreSQL\18\bin\pg_isready.exe`: `127.0.0.1:5432 - no response`, exit code 2.
- PostgreSQL 18 client binaries are installed, but the agent process has no saved credential available. No credential was printed, guessed or reset.

The user's later pgAdmin error resolves the service/port discrepancy: a PostgreSQL server is listening, but the supplied/saved `postgres` credential fails. Database existence is still unknown because authentication did not complete. Correct the saved local credential through the user's authorized pgAdmin/administrator workflow; do not send it to the agent and do not reset it for this task. Then verify that the intended server accepts the connection and that `coachmate_dev` appears in the catalog. Please report only success/failure and the displayed database name/current user.

## API path comparison

`BUSINESS_WORKFLOWS.md` documents business flows but does not declare HTTP routes. The route contract below compares `API_SPECIFICATION.md` to the explicit endpoint list in the Sprint 1 implementation prompt.

| Method | API specification | Sprint 1 prompt | Conflicting path / coverage | Recommended canonical path |
|---|---|---|---|---|
| POST | `/api/v1/auth/register` | `/api/v1/auth/register` | None | `/api/v1/auth/register` |
| POST | `/api/v1/auth/login` | `/api/v1/auth/login` | None | `/api/v1/auth/login` |
| POST | `/api/v1/auth/refresh` | `/api/v1/auth/refresh` | None | `/api/v1/auth/refresh` |
| POST | `/api/v1/auth/logout` | `/api/v1/auth/logout` | None | `/api/v1/auth/logout` |
| GET | `/api/v1/auth/me` | `/api/v1/auth/me` | None | `/api/v1/auth/me` |
| POST | `/api/v1/coaches/me/applications` | `/api/v1/coach-applications` | Resource path differs | `/api/v1/coach-applications` (explicit Sprint 1 path; update proposed spec after decision) |
| GET | `/api/v1/coaches/me/applications` | `/api/v1/coach-applications/me` | Resource path differs | `/api/v1/coach-applications/me` (explicit Sprint 1 path; update proposed spec after decision) |
| GET | `/api/v1/admin/coach-applications` | Same | None | `/api/v1/admin/coach-applications` |
| POST | `/api/v1/admin/coach-applications/{applicationId}/approve` | `/api/v1/admin/coach-applications/{id}/approve` | Parameter name only | `/api/v1/admin/coach-applications/{id}/approve` |
| POST | `/api/v1/admin/coach-applications/{applicationId}/reject` | `/api/v1/admin/coach-applications/{id}/reject` | Parameter name only | `/api/v1/admin/coach-applications/{id}/reject` |
| GET | `/api/v1/admin/users` | Same | None | `/api/v1/admin/users` |
| GET | Not specified | `/api/v1/admin/users/{id}` | Detail endpoint missing from API spec | `/api/v1/admin/users/{id}` |
| `PATCH` | `/api/v1/admin/users/{userId}/status` (status DTO) | `POST /api/v1/admin/users/{id}/suspend` and `/activate` | Method and route shape differ; spec combines status transitions | **Needs decision.** Proposed canonical: `PATCH /api/v1/admin/users/{id}/status` with explicit status and reason, preserving the current API contract. |
| POST | `/api/v1/admin/users/{userId}/organizer-role` | `/api/v1/admin/users/{id}/grant-organizer` | Action suffix differs | **Needs decision.** Proposed canonical: `/api/v1/admin/users/{id}/grant-organizer` to match the explicit Sprint 1 action endpoint. |

No API specification was edited during this re-audit. `BUSINESS_WORKFLOWS.md` supports the identity and promotion rules but is descriptive rather than an endpoint source. The two rows marked “Needs decision” should be approved alongside the proposed canonical paths before implementation.

## Next required user check

Please verify in pgAdmin, without sharing credentials:

1. The saved connection to the intended local PostgreSQL server succeeds.
2. The connected user can query the database list.
3. `coachmate_dev` appears in the list.

If pgAdmin cannot connect, please report the error text with any password, host secret or credential removed. No Phase 1 work or migration should begin until the database connection and target database are verified. Once those pass and the API path choices are settled, request permission to begin Phase 1.
