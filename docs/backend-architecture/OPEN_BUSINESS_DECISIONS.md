# CoachMate business decisions

> Phase 0 decision log. The broader target decisions below supersede older frontend-only assumptions for doubles, course sessions, cancellation snapshots and scoring. See [09_ARCHITECTURE_DECISIONS.md](09_ARCHITECTURE_DECISIONS.md) for the canonical record and [05_API_DESIGN.md](05_API_DESIGN.md) for the proposed endpoint contract.

The supplied implementation prompt resolves the identity decisions below. Other items remain open because they require product, accounting or operational policy. Open items must not block the specified Sprint 1 identity vertical slice unless a later endpoint depends on them.

## Resolved by project instruction

| ID | Decision | Required implementation |
|---|---|---|
| ID-01 | One current role per user | Store one checked scalar `users.role`; do not create `user_roles` or role switching in authenticated product flows. |
| ID-02 | Public registration | Public registration creates only Student and StudentProfile. Ignore/reject role assignment input; never trust a client-supplied role. |
| ID-03 | Coach onboarding | Student submits application; only Admin can approve/reject. Approval atomically changes role to Coach, creates CoachProfile, records reviewer/time, revokes prior refresh sessions and writes audit. Rejection requires a reason, retains Student role and application history, and creates no CoachProfile. |
| ID-04 | Student profile on promotion | Retain StudentProfile after Student→Coach promotion. |
| ID-05 | Organizer grant | Only Admin may grant Organizer; create OrganizerProfile and audit the action. |
| ID-06 | Initial Admin | Bootstrap through a secure one-time operational path; no default credentials or public bootstrap endpoint. |
| ID-07 | Data storage | PostgreSQL schema uses UUID, UTC timestamps, integer BIGINT VND, snake_case and named constraints. Sprint 1 creates seven Identity/Profile tables only. |

## Still open

| ID | Decision required | Evidence / impact |
|---|---|---|
| OBD-03 | Which organizer owns a tournament, and can multiple organizers collaborate? | Current Tournament has no organizer ID; required for future resource authorization. |
| OBD-04 | Can a course have multiple coaches? | Current `Course.coachId` represents one owner; affects revenue split and access. |
| OBD-05 | Does a new Coach course publish immediately or need review? | Current create flow publishes directly; Admin can later change status. |
| OBD-06 | Course cancellation, refund and seat release policy | No student cancellation flow; affects capacity and finance. |
| OBD-07 | Course seat reservation during checkout | Demo creates enrollment/payment locally; production needs atomic reserve and expiry/failure behavior. |
| OBD-08 | Payment provider and state lifecycle | Current payments are simulated; no gateway/webhook or real transaction is in scope. |
| OBD-09 | Tournament payment capture and rejection/refund behavior | Demo marks paid on submission and locally refunded on rejection; no real settlement. |
| OBD-10 | Editing tournament registration after submit/approval | No edit flow; affects bracket cutoff and audit rules. |
| OBD-11 | Doubles account eligibility and duplicate policy details | Target now requires two registered CoachMate accounts and no free-text partner. Confirm which active roles may participate and whether a user may join multiple categories. |
| OBD-12 | Scoring defaults and score dispute/correction authority | Target now requires configurable scoring and result confirmation/publication. Confirm default best-of/points/win-by/cap and correction/appeal flow. |
| OBD-13 | Schedule conflicts, match duration, rest and referee availability | Current scheduler uses fixed waves and lacks availability/rest model. |
| OBD-14 | Coach Pro renewal, cancellation, grace period and billing | Demo subscription is a simulated one-month record. |
| OBD-15 | Review eligibility and moderation | Read-only rating exists; no review creation route. |
| OBD-16 | Attendance | No session or attendance model/flow exists. |
| OBD-17 | Notification events, channels, read synchronization and retention | Shell has local sample/read state only. |
| OBD-18 | PII retention, export, anonymization and deletion | No lifecycle policy exists for contact and partner data. |
| OBD-19 | Reporting periods, timezone and accounting treatment | Current demo mixes snapshots and current settings in reports. |
| OBD-20 | Admin self-suspension, other Admin changes and dual control | Admin actions require reason/audit; self-lockout and high-risk approvals need policy. |
| OBD-21 | Whether to persist assistant queries | Current deterministic assistant needs no raw prompt storage. Default proposal is no persistence. |
| OBD-22 | Whether forecasts/Elo are advisory or operational decisions | Current outputs are estimates; production labels/reliance rules need confirmation. |

Record owner/date/rationale and update relevant API/database documents when an open decision is made. Do not infer policies from seed data or prototype controls.

## New target rules from Phase 1 architecture request

The following items are no longer open: fixed course-session rows; no arbitrary Student/Coach time-slot booking; Singles/Doubles only; Doubles members must be existing CoachMate accounts; transaction stores cancellation-policy snapshot; commission uses effective-dated rules and transaction snapshots; AI cannot approve, settle/refund, alter official score or publish results. Existing frontend/BRD text remains evidence of demo behavior and must not be mistaken for this backend target.
