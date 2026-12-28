# CoachMate Backend — Testing Strategy

## 1. Test pyramid and environments

| Layer | Tool/host | What it proves | Database |
|---|---|---|---|
| Domain unit | xUnit; pure objects | State transitions, role rules, course capacity math, cancellation/commission snapshots, scoring rule semantics | None |
| Application unit | xUnit; fake clock/provider/ports | Use-case validation, actor/ownership decisions, idempotency behavior, transactional command intent | None or focused fake; never use fake to claim PostgreSQL constraint coverage |
| Infrastructure integration | xUnit + Npgsql against dedicated PostgreSQL 18-compatible test DB | Migrations, exact constraints, FK behavior, triggers, serialization/concurrency and rollback | Dedicated `coachmate_test`-style DB only; not `coachmate_dev` |
| API integration/security | `WebApplicationFactory` + real persistence | routing, authentication, cookies/CSRF, rate limit, authorization policies, ProblemDetails, end-to-end state | Dedicated test DB, isolated secrets |
| Provider contract | adapter tests with provider sandbox/fake signed fixtures | signature/replay/idempotency mapping, timeout/retry, amount/reference validation | provider test environment or deterministic fake; never real funds |

No Docker is required for local development. Integration tests may use the installed PostgreSQL service with an explicitly provisioned, isolated test database; CI may provide a managed PostgreSQL service. Test setup must verify database name/role before migrations and fail closed if connection points to `coachmate_dev` or production. Do not create/reset database credentials implicitly.

## 2. High-risk test matrix

### Identity and token security

| Risk | Test |
|---|---|
| Mass assignment/elevation | Register with extra `role=ADMIN`, `accountStatus=SUSPENDED`, `isAdmin=true`; role is Student and status server-assigned. Reject/ignore no privilege field, never honor it. |
| Duplicate email race | Parallel register same normalized email; exactly one user/Profile commits; loser receives stable 409; no orphan profile. |
| Secret exposure | API responses/log capture never contain password hash, raw refresh token after initial cookie, signing key or credentials. |
| Refresh reuse | Rotate once; old token replay revokes current family; new token then fails; audit contains no raw token. |
| Refresh concurrency | Parallel use of one token yields one successor at most; no forked active family. |
| Logout/suspension/role change | Revoke current/all sessions, bump security version, old token rejected; suspended user cannot login/refresh. |
| Cookie/CSRF | HttpOnly/Secure/SameSite attributes, invalid Origin/CSRF rejected on refresh/logout, no wildcard credentialed CORS. |
| Token validation | Reject bad signature, issuer/audience, algorithm, expiry, unknown role and stale security version. |

### Coach/Admin authorization and atomicity

- Student submits an application; Coach/Organizer/Admin cannot submit through Student endpoint.
- Repeated application races hit partial unique pending index and create one pending record.
- Student cannot review; non-Admin cannot approve/reject/grant Organizer.
- Concurrent Admin approve/reject: one succeeds; other sees stale/pending conflict.
- Inject failure after user role update/profile insert; whole approval transaction rolls back with role Student, application Pending, no CoachProfile/session partial state.
- Approval creates profile, updates role/reviewer/time, revokes sessions, increments security version and adds one audit atomically.
- Rejection with blank reason fails; valid rejection preserves Student and creates no CoachProfile.
- Organizer grant atomically creates profile and revokes sessions; duplicate grant is conflict; Student cannot promote self.
- Suspended accounts are denied by all protected policies even with an unexpired JWT.

### Courses, policy and payment

- Course session ordering, duration/timezone, min/max and fixed schedule validity.
- Parallel enrollments at remaining capacity: never exceed max; one duplicate student/course active enrollment only.
- Hold expiry/payment failure releases capacity exactly once; retry with same idempotency key returns same resource; different payload with same key conflicts.
- Enrollment stores exact fee, payment fee, commission version/rate/amount and cancellation policy snapshot; later policy changes leave it unchanged.
- Cancel before/after policy cutoff yields expected full/partial/no refund; cumulative refunds cannot exceed captured amount.
- Webhook invalid signature changes no state; duplicate valid provider event posts one settlement/ledger/outbox entry; out-of-order events cannot regress terminal state.
- Review is allowed only for completed enrollment and one review/enrollment; rating average derives from review records.

### Tournament, doubles, scoring and scheduling

- Singles registration has exactly one valid account; doubles exactly two distinct existing accounts; name-only partner is rejected.
- Missing/duplicate member, wrong role/eligibility, duplicate active participant/category, deadline/capacity conflict and concurrent entry are rejected without partial member/payment records.
- Deferred trigger rejects committed 0/extra members and mismatch of category format; member reservation release on rejection/cancel permits valid later retry while preserving history.
- Custom scoring rules reject invalid best-of, set count, cap and winner; match cannot change rule version after scoring starts.
- Score tests cover service rule: points-to-win, win-by, cap, allowed number of sets, no ties, exactly one match winner, participant membership.
- Schedule concurrent court/referee overlaps are rejected by GiST exclusion constraint; boundary-touch intervals are allowed; inactive resources cannot be assigned.
- Submitted result is not public; only confirmation/publication state exposes official result. Stale result updates fail. Repeated publish/progression advances bracket once.
- Byes have one entrant, no score and explicit advancement; no fabricated sets.

### Finance, notifications and AI

- Commission effective date selection at boundary and overlap rejection; historical transaction snapshots unchanged after rule update.
- Concurrent payout generation is idempotent; payout arithmetic reconciles to immutable ledger; failed provider transfer remains reconcilable.
- Audit/ledger update/delete attempts fail under runtime DB role. Retention/anonymization does not cascade-delete financial history.
- Outbox inserts are atomic with state changes; duplicate dispatch is harmless; retry/backoff and poison-message handling are bounded.
- Notification read operations are owner-scoped and idempotent.
- AI endpoint derives role from claims, applies resource scope and returns advisory label/algorithm version. No AI output can mutate approval/payment/refund/official score state. Raw prompts are absent from logs/storage.

## 3. Migration and test data strategy

1. Provision a named test database/user separate from dev. Log only host/database/role-safe identifiers, never password.
2. Apply migration once to clean integration database, then verify `__EFMigrationsHistory`, expected tables, FK/check/index names and trigger definitions.
3. Run integration tests in isolation/schema per worker; use deterministic IDs/clock and cleanup test-owned rows only.
4. Add transaction rollback tests with controlled fault injection at each multi-table transition.
5. For DB constraints, issue direct SQL violating unique/FK/check/trigger rules and assert PostgreSQL rejects it; API tests alone do not prove the constraint exists.
6. Never run reset/drop/clean scripts unless current database identity has been positively checked and a test-only marker/role is present.

## 4. Completion reporting

Report command, target .NET SDK, PostgreSQL server version/database identity (no secrets), exit code, pass/fail count and skipped external-provider tests. Do not mark a PostgreSQL test passed when it used an in-memory provider. Record NU1900 audit-source warning separately from restore/build result if it occurs.
