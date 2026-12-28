# CoachMate Backend — Architecture Decisions

This record distinguishes confirmed business rules, design choices, and open decisions. “Confirmed” reflects the current Sprint 1/Phase 1 instructions, not a claim that the current frontend already enforces the rule.

## 1. Confirmed business decisions

| ID | Decision | Design consequence |
|---|---|---|
| B-01 | One current role/account: Student, Coach, Organizer or Admin | `users.role`; no `user_roles`; one role claim only. |
| B-02 | Public registration creates Student only; client cannot supply role/status/admin flags | Server sets role and status; user + StudentProfile in one transaction. |
| B-03 | Coach requires Student application and Admin approval | Pending partial unique index; approval is atomic role/profile/session/audit transition; rejection requires reason and preserves Student. |
| B-04 | Organizer is granted only by Admin | Dedicated grant use case; OrganizerProfile, session revocation and audit atomic. |
| B-05 | Course schedule is a fixed set of sessions | `course_sessions`; no arbitrary Student booking of a Coach slot. |
| B-06 | Tournament formats are Singles and Doubles only | No team tournament model or status. |
| B-07 | Doubles has two registered CoachMate member accounts | Required two user FKs; no text-only partner; category membership/duplicate rules. |
| B-08 | Cancellation/refund policy can be configured; each booking/registration keeps its decision snapshot | Immutable policy versions + JSONB snapshot of evaluated rule/tier at transaction time. |
| B-09 | Scoring is configurable; validate set and point rules; official result has confirmation/publication flow | Versioned scoring rules; match result status lifecycle; score and winner checks. |
| B-10 | Admin configures effective commission; transaction snapshots applied rate; Coach and Organizer payouts are supported | Effective-dated commission; immutable transaction snapshots and payout ledger. |
| B-11 | AI is support only | AI cannot approve, settle/refund, overwrite official score or publish outcome. |

## 2. Architecture decisions

| ID | Choice | Reason / trade-off |
|---|---|---|
| A-01 | Modular monolith, four projects, one initial database/DbContext | Simple deployment and transaction consistency for small team; module boundaries allow later extraction. |
| A-02 | Controllers with `/api/v1` URL prefix | One route style, explicit OpenAPI contracts; no versioning package until a second version is needed. |
| A-03 | Domain independent of EF/ASP.NET; Application owns use cases/ports; Infrastructure implements persistence/providers | Testability and stable business rules; module-specific ports avoid generic repository boilerplate. |
| A-04 | UUID, snake_case, UTC `timestamptz`, integer VND BIGINT, status CHECK constraints | Consistent keys/time/money; evolving states remain migration-manageable. |
| A-05 | Typed optional payment-target FKs + exactly-one CHECK | Referential integrity is enforced without unsafe polymorphic `(type,id)`. |
| A-06 | Unified `payouts` table | Coach/Organizer payout lifecycle is the same; `payee_role_snapshot` records historical category while one user FK maintains integrity. Separate tables would duplicate state rules. |
| A-07 | Keep audit/ledger/history immutable; use RESTRICT and explicit corrections | Preserves evidentiary and financial history; status/anonymization policy is separate from physical deletion. |
| A-08 | AI prompt/usage tables omitted for deterministic MVP | No LLM/billing history exists and raw prompt retention is unnecessary. Add only after provider/privacy policy decision. |
| A-09 | Local development uses native PostgreSQL; no Docker dependency | Matches current environment brief and avoids extra local service requirement. Dedicated test DB remains required. |
| A-10 | Outbox and idempotency records are first-class | Makes state transition + event atomic and protects retries/webhooks. Adds a small amount of infrastructure work. |

## 3. Existing demo vs target backend

| Area | Existing demo/SRS evidence | Confirmed target design | Reconciliation |
|---|---|---|---|
| Identity | Role switcher/fixture account is local demo only | Real server-owned single role | Do not map role switcher to auth or allow client elevation. |
| Doubles | Prototype asks for partner display name | Both members must be registered CoachMate accounts | Backend requires user IDs; no text-only fallback. Frontend migration is outside Phase 1. |
| Course schedule | Demo has day/time summaries and a single schedule shape | Fixed session collection | `course_sessions` normalizes each planned session; session edit after enrollment still needs policy. |
| Payment | Demo marks payment as simulated/completed, no gateway | Provider-neutral future transaction/refund lifecycle | Never treat demo state as settlement; real provider remains unselected. |
| Scoring | Demo accepts unequal 0–30 scores without set validation | Custom scoring rules and official confirm/publish | New scoring model supersedes demo score simplification. |
| Ratings | Demo keeps coach rating sum/count; review text not persisted | One review linked to a completed enrollment | Aggregate is derived from reviews to avoid drift; written only after completion. |
| Organizer ownership | Demo shares tournament state; no real assignment | One owner per tournament in v1 design | Collaboration/team access is not included until approved. |

These are target-vs-demo differences, not reasons to change current frontend in Phase 1.

## 4. Open decisions before affected implementation

| ID | Decision needed | Affected design/phase |
|---|---|---|
| O-01 | Email verification/password reset, activation/status behavior and delivery provider | Public release identity and user tables/endpoints |
| O-02 | Approve canonical paths where old `API_SPECIFICATION.md` differs: Coach application routes, suspend/activate, Organizer grant | API implementation. Proposed paths are in `05_API_DESIGN.md`; no silent change to old spec. |
| O-03 | Which roles can be Doubles members (Student only, or any active account including Coach); eligibility by category/skill | Registration validator and unique participation indexes |
| O-04 | Cancellation tiers, cutoff timezone, policy authoring permissions, policy effective time and whether refunds can be partial | Policy UI/API and refund behavior |
| O-05 | Payment provider/methods, authorization/capture timing, expiry, retries, fees and webhook contract | Payment integration; no provider-specific endpoint should be implemented before selection |
| O-06 | Course schedule change/cancellation after enrollments, seat hold expiry and behavior when minimum students is unmet | Course lifecycle, notifications and payment/refund |
| O-07 | Tournament Organizer collaboration/delegation and Admin override scope | Ownership schema/policies |
| O-08 | Scoring defaults, exact set/point rules, result confirmer identity and whether submitter must differ from confirmer | Scoring-rule seed and official result lifecycle |
| O-09 | Payout period, eligibility, approval separation, bank transfer provider, withholding/tax and failed-transfer reconciliation | Finance/pay-out lifecycle |
| O-10 | Reporting timezone and VND rounding/accounting recognition rules | Finance calculations and reports |
| O-11 | Referee login requirement, availability/working hours and court venue ownership | Referee model/scheduling |
| O-12 | AI query retention/provider/SLA if an external model is later introduced | AI audit/usage tables and privacy controls |

## 5. Review gates

Before Phase 2, review these high-risk details explicitly:

1. Confirm the DBML route/table model, especially composite FK and partial-index notes; DBML is a review artifact and does not itself create trigger/exclusion SQL.
2. Approve the exact route list in `05_API_DESIGN.md` or request changes to `API_SPECIFICATION.md` before code.
3. Confirm target PostgreSQL connection and database identity read-only. Current Phase 0 re-audit could not verify connection/auth/database from the agent session; do not apply migration until this is resolved.
4. Confirm which open policy decisions are in Phase 2 vs deferred to their module sprint.
5. Approve DDL, migration SQL and role privileges before first database update.

## 6. Phase 1 readiness

The proposed architecture is internally consistent at design level and the full schema/API/workflow artifacts are prepared for review. It is **not approved for implementation** yet: API route discrepancies and policy decisions remain, DBML's PostgreSQL-specific trigger/index semantics need migration review, and the current agent session could not verify `coachmate_dev` connectivity. Phase 2 must wait for review/approval and a read-only database preflight.
