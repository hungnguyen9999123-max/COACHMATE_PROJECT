# Backend Implementation Roadmap

> The full Phase 1 design deliverables are in `00_BACKEND_ARCHITECTURE_OVERVIEW.md` through `09_ARCHITECTURE_DECISIONS.md`. Sprint 1 code is not part of that design phase and remains gated on review and database preflight.

Roadmap follows the requested sprint sequence. The identity and database decisions in Sprint 1 are resolved by the project instruction and documented in `OPEN_BUSINESS_DECISIONS.md`. Sprint 1 implementation is authorized by that instruction; runtime availability is an environment prerequisite.

| Sprint | Objectives and tasks | Dependencies / parallel work | Deliverables and acceptance criteria |
|---|---|---|---|
| 0 — Audit and Architecture | Complete frontend route/workflow/data/AI audit; document threat model, API/DTO and migration conventions; record resolved and open decisions. | Frontend source and project prompt. | Architecture docs; all 4 roles/5 AI documented; explicit decision record; no frontend changes. |
| 1 — Backend Foundation and Authentication | Create .NET 10 solution/projects; connect to native PostgreSQL 18; EF Core initial Identity/Profile migration; structured logging/ProblemDetails/Swagger/health; registration/login/refresh/revoke; single-role policies; Student→Coach application/review; Admin Organizer grant/bootstrap; audit; tests. | Requires verified target DB connection, working .NET SDK/runtime and approved route contract. No Docker dependency. | Local API health, OpenAPI, migration in an explicitly verified dev DB, token rotation/revocation and coach-review transaction tests, role enforcement, no committed secrets. |
| 2 — Course Marketplace | Coach profiles/courses, public browse/search/filter/sort/detail; image key support if selected; moderation boundaries; recommendation algorithm port and parity fixtures. | Sprint 1 identity. Course APIs, read UI adapter and deterministic recommendation service can run in parallel after DTO/schema decision. | Published-only search parity; owner-only Coach writes; 1–3 recommendation result with score/reasons matches seeded TS fixtures; paging/validation tests. |
| 3 — Enrollment, Payment and Student Activities | Atomic enrollment/reservation; payment order abstraction/provider sandbox only after selection; student course/tournament/payment listing; profile; confirmation; review decisions if approved. | Sprint 2 course. Payment provider and cancellation/refund/seat-release policy are blockers for real payments. | Duplicate and capacity race tests; idempotency; immutable transaction snapshots; activity/payment ownership tests; simulated mode clearly separated if retained. |
| 4 — Tournament Management | Organizer ownership; tournament create/update, entry create/list, approve/reject, courts/referees and economics projection. | Sprint 1 and payment policy. Tournament config, resource management and read-only discovery can parallel after schema/permissions. | Authorized organizer ownership; duplicate/capacity constraints; registration state transitions; audit and financial formula parity. |
| 5 — Bracket, Match and Results | Port classic/AI bracket; resource scheduling; match score validation/progression; standings; versioned bracket. | Sprint 4 and tournament score policy, match duration/conflict/rest rules. Pairing port, match APIs and concurrency testing can parallel around shared fixtures. | Deterministic parity on current test fixtures; no duplicate bracket under retry; winner progression; court/referee conflict and concurrent score tests. |
| 6 — AI and Notifications | Port assistant/recommendation/forecast/scheduler/Elo as server services; authenticated context; persisted notifications; optional SignalR/Hangfire only when justified. | Modules providing data; approved assistant data retention and notification event/recipient rules. AI parity and notification inbox can parallel. | Tests for all five current algorithms, role/resource scope tests, confidence/prediction labels, durable unread inbox; no unsolicited LLM dependency. |
| 7 — Admin, Testing and Deployment | Admin accounts/moderation/settings/reports/activity; authorization audit; integration/security/load tests; CI build; production deployment, backups/monitoring/runbooks. | All prior modules and finance/PII decisions. Admin/API and operational readiness can parallel after integrated contracts. | Admin-only write policies, audited actions, financial reconciliation accepted, restore drill, health/readiness checks, versioned OpenAPI, deployment sign-off. |

## Suggested ownership

Assign one owner each for API/Identity, domain/finance/tournament, frontend integration, and QA/DevOps after team availability is known. Pair-review authorization, payment and tournament concurrency changes. Team names are intentionally not assigned because current project docs list EXE201/older course details and do not confirm the current team roster or availability.

## Parallel work boundaries

- API contract, domain parity fixture, and read-only UI adapter work can proceed in parallel once DTOs and authorization decisions are approved.
- Course catalog and profile endpoints can be developed in parallel after Identity IDs and ownership policies are stable.
- Tournament resource CRUD and student discovery can parallelize, but bracket/results must share a versioned match contract.
- AI algorithms can port independently by feature; production rollout depends on resource authorization and data history tests.
- Payment provider integration is a critical-path dependency for real checkout, refunds and subscription billing. Do not fake production settlement.

## Recommended first implementation task

Once the local .NET 10 and PostgreSQL environment is available, implement Sprint 1 in vertical slices: schema/migration and registration first, then token lifecycle, coach application review, Admin Organizer grant and audit. Keep unresolved product areas outside this sprint.
