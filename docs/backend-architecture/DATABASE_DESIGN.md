# CoachMate PostgreSQL Database Design

> **Superseded for target-schema decisions by the reviewed Phase 1 design:** [02_DATABASE_DESIGN.md](02_DATABASE_DESIGN.md) and full ERD [03_DATABASE_ERD.dbml](03_DATABASE_ERD.dbml). This earlier file documents the first seven-table Identity/Profile proposal; use it as Phase 0 history only.

## Status and design decisions

This is the earlier Phase 0 schema proposal retained for traceability. Its confirmed Identity decisions remain applicable, but its full-module target catalog is superseded by `02_DATABASE_DESIGN.md`. Nothing here is a current database or migration.

- PostgreSQL with EF Core; UUID primary keys; snake_case table and column names.
- UTC `timestamptz` for instants; `date` for event/course calendar dates; `time` only where the existing course time is a single local time. Store a timezone identifier for event venues before scheduling across zones.
- BIGINT VND amounts, always integer đồng, plus explicit currency where a record may be multi-currency. Never use floating point for money.
- `varchar` plus named `CHECK` constraints for role/status/mode values. Do not use PostgreSQL enums for these frequently evolving labels.
- Identity fields and role single-assignment follow this prompt: `users.role` is the one current role. There is no `user_roles` table.
- Public registration always creates `STUDENT`. Admin alone may grant `ORGANIZER`. A student becomes `COACH` only by approved application.
- Profiles are one-to-one per user. Retain `student_profiles` after promotion. Create `coach_profiles` only on approval. Role access uses current `users.role`.
- Audit and financial histories are append-only or status-transitioned; do not hard-delete them.
- `jsonb` is limited to allow-listed audit metadata, provider payload evidence and outbox payloads that must retain flexible event shape. Business attributes remain typed columns/relations.

## Sprint 1 schema

### `users`

Purpose: credential and current identity/role.

| Column | Type | Nullable / rule |
|---|---|---|
| `id` | `uuid` | PK |
| `email` | `varchar(320)` | NOT NULL; preserve display form |
| `normalized_email` | `varchar(320)` | NOT NULL; lowercase + trim in application; unique |
| `password_hash` | `text` | NOT NULL; framework password hasher output only |
| `display_name` | `varchar(120)` | NOT NULL, trim, non-empty |
| `phone` | `varchar(32)` | NULL; normalized separately if uniqueness later needed |
| `role` | `varchar(20)` | NOT NULL; `STUDENT`, `COACH`, `ORGANIZER`, `ADMIN` |
| `account_status` | `varchar(20)` | NOT NULL; `ACTIVE`, `SUSPENDED` |
| `email_verified_at` | `timestamptz` | NULL; no verification workflow promised in Sprint 1 |
| `created_at` | `timestamptz` | NOT NULL UTC |
| `updated_at` | `timestamptz` | NOT NULL UTC |
| `row_version` | `integer` | NOT NULL; EF optimistic concurrency token, increment on mutation |

Indexes: unique `normalized_email`; `(role,account_status,created_at desc)` for admin user lists. No unique index on `email` is needed because normalized email is canonical for identity lookup.

### `refresh_sessions`

Purpose: opaque refresh token rotation, family reuse detection and revocation.

| Column | Type | Nullable / rule |
|---|---|---|
| `id` | `uuid` | PK |
| `user_id` | `uuid` | NOT NULL FK `users(id)` ON DELETE RESTRICT |
| `family_id` | `uuid` | NOT NULL; identifies rotation chain |
| `token_hash` | `bytea` | NOT NULL unique; hash of opaque random token, never plaintext |
| `replaced_by_session_id` | `uuid` | NULL FK this table |
| `created_at` | `timestamptz` | NOT NULL |
| `expires_at` | `timestamptz` | NOT NULL and greater than creation |
| `revoked_at` | `timestamptz` | NULL |
| `revoke_reason` | `varchar(40)` | NULL; allow-listed values |
| `created_by_ip` | `inet` | NULL; retention/privacy policy applies |
| `user_agent` | `varchar(512)` | NULL |

Indexes: unique `token_hash`; `(user_id,revoked_at,expires_at)` and `(family_id,created_at)`. Reuse of an already consumed token revokes active sessions in the family.

### `student_profiles`

Purpose: learner preferences/attributes, including retained profile when current role changes.

`user_id uuid PK/FK users(id) ON DELETE RESTRICT`; `area varchar(80) NULL`; `skill_level varchar(30) NOT NULL CHECK` over the four current levels; `avatar_object_key varchar(512) NULL`; `created_at timestamptz NOT NULL`; `updated_at timestamptz NOT NULL`; `row_version integer NOT NULL`. Registration creates this row in the same transaction as the Student user.

### `coach_profiles`

Purpose: approved coach public/operational profile.

`user_id uuid PK/FK users(id) ON DELETE RESTRICT`; `bio text NOT NULL DEFAULT ''`; `area varchar(80) NOT NULL`; `rating_sum integer NOT NULL DEFAULT 0 CHECK >=0`; `rating_count integer NOT NULL DEFAULT 0 CHECK >=0`; `avatar_object_key varchar(512) NULL`; `created_at timestamptz NOT NULL`; `updated_at timestamptz NOT NULL`; `row_version integer NOT NULL`. `specialties` should be a normalized child table in the target schema, or a PostgreSQL `text[]` if the team chooses a simple list. Rating fields are initialized on approval; no review write flow exists yet.

### `organizer_profiles`

Purpose: profile for an Admin-granted Organizer account.

`user_id uuid PK/FK users(id) ON DELETE RESTRICT`; `display_name varchar(120) NOT NULL`; `contact_email varchar(320) NULL`; `contact_phone varchar(32) NULL`; `created_at timestamptz NOT NULL`; `updated_at timestamptz NOT NULL`; `row_version integer NOT NULL`. Admin role-grant transaction creates this profile. Only collect contact details required for organizer operations.

### `coach_applications`

Purpose: retain applications and review decisions separately from the active coach profile.

`id uuid PK`; `user_id uuid NOT NULL FK users(id) ON DELETE RESTRICT`; `bio text NOT NULL`; `area varchar(80) NOT NULL`; `status varchar(20) NOT NULL CHECK IN ('PENDING','APPROVED','REJECTED')`; `reviewed_by_user_id uuid NULL FK users(id) ON DELETE RESTRICT`; `reviewed_at timestamptz NULL`; `rejection_reason varchar(1000) NULL`; `created_at timestamptz NOT NULL`; `updated_at timestamptz NOT NULL`; `row_version integer NOT NULL`.

Application fields are deliberately limited to profile information already supported by `Coach` and the new explicit workflow. No file upload or credential/qualification claims are added in this sprint. A partial unique index permits at most one PENDING application for a user; historical rejected/approved applications remain. Constraints tie `PENDING` to empty review fields, `APPROVED` to reviewer/time and empty rejection reason, and `REJECTED` to reviewer/time and non-empty reason. Approve is allowed only for a pending application whose user is currently STUDENT.

### `audit_logs`

Purpose: immutable actor/resource/action record.

`id uuid PK`; `actor_user_id uuid NULL FK users(id) ON DELETE SET NULL` (NULL only for bootstrap/system); `action varchar(80) NOT NULL`; `resource_type varchar(80) NOT NULL`; `resource_id uuid NULL`; `occurred_at timestamptz NOT NULL`; `correlation_id uuid NOT NULL`; `metadata jsonb NOT NULL DEFAULT '{}' CHECK jsonb_typeof(metadata)='object'`. Indexes `(occurred_at desc)`, `(actor_user_id,occurred_at desc)`, `(resource_type,resource_id,occurred_at desc)`. Metadata contains an allow-list of IDs/status/reason, never credentials or tokens. Audit insert shares the transaction with the security-sensitive state transition.

## Full target schema after Sprint 1

| Table | Purpose and key columns | Main constraints / indexes |
|---|---|---|
| `coach_specialties` | `coach_user_id`, `specialty` | Composite PK; profile FK restrict; unique normalized specialty per coach. |
| `courses` | ID, coach user, title/type/level/area/venue, start date, session count/minutes/days/time, min/max students, price, goal/requirement, status, cover object key, timestamps/version | Coach FK; checks price >=0, valid min/max, sessions and minutes >0; indexes for published/start date, coach/status, area/level/status. |
| `course_sessions` | ID, course ID, sequence, starts/ends, venue/court reference if available, status | Unique course/sequence; end after start; indexed by course/start. Add after independent class session UI is required. |
| `course_enrollments` | ID, course/student IDs, status, payment-time price/commission rate/amount/payment fee snapshots, completion/cancellation timestamps, timestamps/version | FKs restrict; idempotency/reference to payment transaction; partial unique active `(course_id,student_user_id)` once cancellation policy is finalized; capacity index. |
| `payment_transactions` | ID, payer user, purpose/status, VND amount and fee, currency, provider/method/reference, internal reference FKs, idempotency key, timestamps | FKs; unique idempotency/provider reference; amount/fee nonnegative; immutable amount after create; state transition controlled in service. No card secrets. |
| `payment_webhook_events` | ID, provider, external event ID, received time, verified time, processing status, payload hash, allow-listed payload JSONB | Unique provider/event; webhook replay/idempotency; redact PII and credentials. |
| `refunds` | ID, payment transaction ID, requested by/reason, amount, status, provider ref, timestamps | Payment FK; amount >0 and <= refundable balance enforced transactionally; unique provider refund ID. |
| `tournaments` | ID, organizer user, name/format/level/event date/timezone/venue, fee/deadline/caps/court count/prize/rules/status/champion/timestamps/version | Organizer FK; positive caps/min<=max, nonnegative fee; index owner/date and public status/date. |
| `tournament_categories` | ID, tournament ID, category name/format/level/capacity/fee override/status | FK; unique name per tournament; check capacity/fee. Use only if one tournament needs multiple categories; current demo has one format/level per tournament. |
| `tournament_registrations` | ID, tournament and applicant user IDs, status/review, fee/payment fee snapshots, timestamps/reviewer/version | FKs; indexes tournament/status/created and user/date; active duplicate rule must match approved singles/doubles identity policy. |
| `tournament_registration_members` | ID, registration ID, nullable user ID, display name snapshot, `member_order` | Unique registration/order; one/two members by format validated in application and with constraints where feasible; preserve participant display snapshot. |
| `courts` | ID, organizer, venue, name, court number, active, timestamps | Unique organizer/venue/court number; referenced courts cannot be removed while scheduled matches use them. |
| `matches` | ID, tournament/category/bracket round, sequence, two nullable registration members/registration IDs, winner, bye/status, court/referee, scheduled range, version | FKs; unique round/sequence; valid participant/winner relationships; overlap constraints after duration policy. |
| `match_sets` | Match ID, set number, side A/B points | Composite PK; positive set number; points >=0; complete match winner/set-count validation in service. |
| `financial_transactions` | ID, type, reference payment/tournament, amount/currency, occurred time, immutable description | FKs and indexes; accounting policy needed before claiming as a balanced ledger. Preserve historical transaction values. |
| `commission_rules` | ID, scope, percent/rate, effective from/to, created by | Valid non-overlapping effective periods and bounded rates; snapshot matched rule into enrollment/payment at transaction time. |
| `coach_payouts` | ID, coach user, period, amount/currency, status, external reference, timestamps | Coach FK; unique period/reference policy; payout totals reconcile to immutable transaction ledger. |
| `organizer_payouts` | ID, organizer user, tournament/period, amount/currency, status, reference, timestamps | FKs; unique payout key; reconcile tournament net amounts. |
| `ai_interactions` | Optional ID/user, feature/version, resource IDs, request time, outcome summary | No raw question by default; add only after retention/evaluation approval. |
| `ai_usage_records` | Optional ID/user/feature, algorithm version, count/latency/result category, time | Aggregate/minimized data only; no per-question log unless privacy purpose approved. |
| `notifications` | ID/recipient, type/title/body/action URL, created/read/expiry | Recipient FK; unread/time index; action URL allow-list at service. |
| `outbox_messages` | ID/event type/aggregate ID, JSONB payload, created/processed/attempt count | Durable event delivery, idempotent consumer key; add when asynchronous integration is needed. |
| `system_settings` | ID/key/typed scalar values/effective time/updated by/version | Unique key; restrict dynamic JSONB to genuinely variable values; audit updates; transaction snapshots for rates. |
| `idempotency_records` | ID, user, key, operation, request hash, response status/reference, created/expiry | Unique user/key/operation; TTL cleanup; replay only when request hash matches. |

The six target entities `course_sessions`, categories, payouts, AI history, webhook/outbox and payment gateway records are future modules, not Sprint 1 scope. The exact minimum Sprint 1 tables are the seven above. Database-level FK/unique/check/partial indexes and transaction requirements are specified in `DATABASE_CONSTRAINTS.md`.

## Relationships and profile lifecycle

One `users` row owns zero or one profile of each type, through profile PK/FKs. A Student registration creates a StudentProfile. Approved promotion retains that profile and creates one CoachProfile. Admin grants Organizer by atomically changing current role and creating OrganizerProfile. Existing profile rows may remain for history when role changes, but all access checks use the current role. There is no role join table and no coach profile for pending/rejected applications.

## Migration boundary

Sprint 1 initial migration includes only `users`, `refresh_sessions`, `student_profiles`, `coach_profiles`, `organizer_profiles`, `coach_applications`, and `audit_logs`. Do not seed the frontend's mock users as real credentials. Bootstrap an Admin only through a one-time secure deployment procedure. All future tables are added in later, additive migrations after module contracts are approved.
