# CoachMate Backend — Thiết kế database PostgreSQL 18

## 1. Trạng thái và nguyên tắc

Đây là schema đích để review, chưa phải migration. **Không tạo bảng trực tiếp hoặc áp dụng migration trong Phase 1.** Schema gồm 32 bảng lõi; hai bảng lưu AI usage bị loại khỏi schema hiện tại vì algorithms deterministic không cần lưu prompt/token/cost. Có thể bổ sung khi chọn AI provider và retention policy.

- PostgreSQL 18; PK UUID; tên snake_case.
- Thời điểm là `timestamptz` UTC. Ngày thi đấu/khóa học hiển thị theo IANA `time_zone_id` của venue.
- Tiền VND là `BIGINT` đơn vị đồng, không dùng float/decimal để tính tiền. Phần trăm commission lưu basis points (`integer`); làm tròn theo rule tài chính được snapshot.
- Enum trạng thái dùng `varchar + CHECK` thay vì native PostgreSQL enum để migration thay đổi được.
- FK chính sách xóa mặc định `ON DELETE RESTRICT`; không cascade xóa payment, enrollment, registration, match, payout hoặc audit.
- `jsonb` chỉ dành cho policy snapshot có nhiều tier, allow-listed event metadata và system setting value thực sự linh hoạt. Không dùng JSON thay cho quan hệ thành viên/match/payment.
- Table names/columns trong DBML là logical target; Phase 2 phải tạo migration và review SQL trước khi apply.

## 2. Danh sách bảng đích (32 bảng)

### Identity & profile — 7 bảng

| Bảng | Khóa/liên kết và dữ liệu chính | Constraint/index trọng yếu |
|---|---|---|
| `users` | `id`, email/normalized email, password hash, tên, phone, một `role`, account status, email verification, security version, timestamps, row version | Unique normalized email; role/status/name checks; index role/status/created |
| `refresh_sessions` | user, family, token hash, replace link, expiry, consumed/revoked, IP/agent | Unique token hash; một current token/family; expiry check; FK RESTRICT |
| `student_profiles` | user PK/FK, area, skill, avatar key | One-to-one; retain after role promotion |
| `coach_profiles` | user PK/FK, bio, area, controlled `specialty_codes text[]`, avatar key | One-to-one, only create on approved application. Specialty codes are a small controlled list; add normalized taxonomy only if specialty management/search becomes a product requirement. |
| `organizer_profiles` | user PK/FK, contact display fields | One-to-one, only Admin grant |
| `coach_applications` | applicant, bio/area, status, reviewer/time, rejection reason, row version | Partial unique pending per user; review-state check |
| `audit_logs` | actor nullable for system, action, resource, correlation, allow-listed metadata | Append-only; indexes time, actor/time, resource/time |

Coach specialties are a small fixed controlled `text[]` label list. They are not a separate table because no taxonomy administration/relational filters are specified. Add a child taxonomy table only if those needs are confirmed.

### Cancellation policy — 1 table

`cancellation_policies` stores immutable, versioned policy definitions for course or tournament bookings. Policy row contains `product_type`, `version_no`, effective range, rules (refund/cutoff tiers), active state and audit timestamps. No in-place rewrite of a version referenced by a transaction. Each enrollment/registration/refund references the version and stores a `policy_snapshot` JSON object containing the exact evaluated thresholds, fees and result at booking time. `jsonb` is justified because a policy can have a variable number of time/refund tiers; validate shape/version in Application and persist a canonical allow-listed snapshot.

### Courses — 4 tables

| Bảng | Key fields and rules |
|---|---|
| `courses` | owner coach, title/description/content/objectives/requirements, type/skill, venue and timezone, total fee VND, minimum/maximum seats, lifecycle state, timestamps/version. `1 <= min <= max`, price >= 0. |
| `course_sessions` | course, sequence, starts/ends UTC, venue/timezone snapshot, state. Unique course+sequence; end > start. Sessions are fixed rows created/edited by Coach; Student does not book arbitrary private slots. |
| `course_enrollments` | course/student, state, price + payment fee + commission snapshots, policy version + policy snapshot, payment expiry, row version. A pending-payment/confirmed enrollment occupies capacity. |
| `course_reviews` | one review per completed enrollment, 1–5 stars, optional text, timestamps. Unique enrollment; course/coach/reviewer are derived through enrollment to avoid duplicate identity columns. |

Capacity race: Application starts a transaction, locks the course row `FOR UPDATE`, reads active seat-holding enrollments, verifies max, inserts the enrollment/payment order and commits. Cancellation/expiry releases the seat in the same transaction. All enrollment writes go through this use case; a unique partial index blocks duplicate active student/course enrollment. Use row-version/state guards for edits. A DB maintained counter is not introduced until profiling proves the serialized count query is a bottleneck.

### Payment — 4 tables

| Bảng | Key fields and rules |
|---|---|
| `payment_transactions` | payer, amount VND, purpose/provider/method, provider ref, idempotency key, state, timestamps, and nullable typed target FKs to enrollment/registration/CoachPro subscription. Exactly one target FK is non-null. |
| `payment_webhook_events` | provider, provider event ID, payment FK, verified signature/time, minimal payload evidence, processing state. Unique provider+event ID. |
| `refunds` | source payment, amount, state, reason, idempotency key, policy version/snapshot, provider reference, actor/timestamps. Append lifecycle; never overwrite payment as if no payment occurred. |
| `coach_pro_subscriptions` | coach user, start/end, status, price VND snapshot, payment link via target FK, lifecycle timestamps/version. |

`payment_transactions` checks `num_nonnulls(course_enrollment_id, tournament_registration_id, coach_pro_subscription_id) = 1`. FKs have `RESTRICT`. Retries are separate attempts with idempotency keys; provider event replay is deduplicated in PostgreSQL. MVP browser-simulated payments remain isolated and must not call this backend as settled real money.

### Tournament — 4 tables

| Bảng | Key fields and rules |
|---|---|
| `tournaments` | owning Organizer, title/rules/venue/timezone, dates/deadline, status, timestamps/version. One owner for v1; team delegation is open policy. |
| `tournament_categories` | tournament, `SINGLES`/`DOUBLES`, level/category constraints, entry fee VND, capacity/minimum, scoring rule, status. No Team Tournament. |
| `tournament_registrations` | category, student applicant, status/reason, fee/payment-fee/commission snapshots, policy version/snapshot, idempotency key, row version. |
| `tournament_registration_members` | registration/category, CoachMate `user_id`, member ordinal, active reservation state. Both doubles members are registered users; no name-only partner. |

Use member count 1 for singles and 2 for doubles; unique `(registration_id,user_id)` and member ordinal. A deferred constraint trigger verifies committed registration member count and category format. Unique active `(category_id,user_id)` participation prevents overlapping team entries; trigger keeps active reservation state in sync with parent registration status. Application locks the category, checks deadline/capacity/eligibility and inserts registration+members atomically. Rejected/cancelled history is retained and releases participant/capacity reservations.

### Scoring & match — 5 tables

| Bảng | Key fields and rules |
|---|---|
| `scoring_rules` | tournament/category, name/version, best-of set count, points to win, win-by, cap, effective state, created by. Immutable once a match uses it. |
| `courts` | tournament, name/venue, active state; unique tournament+name. |
| `referees` | tournament, display name, protected contact fields, active state. Resource record, not necessarily a login account. |
| `matches` | tournament/category, round/slot, participant registration FKs, winner registration FK, court/referee, time range, scoring-rule FK, result lifecycle fields, row version. Winner must be one of the participants. |
| `match_sets` | match, set number, score A/B; unique match+set number; nonnegative and unequal scores; full rule validation in Application. |

Match states distinguish scheduled/in-progress/submitted/confirmed/published/bye/cancelled. Score submission is not publication. A referee/authorized official confirms; Organizer publishes. A bye advances one participant without a fake score. Transactions lock match+bracket version, validate scoring rule, sets and winner, then propagate winner to next slot exactly once. Reject stale `row_version`.

Scheduling: define `scheduled_start_at`/`scheduled_end_at`; `end > start`. Add PostgreSQL GiST exclusion constraints over active match time ranges for a court and referee (`btree_gist` extension), plus service-level conflict checks under a tournament scheduling lock. If extension privilege is not available, the alternative is a serialized slot reservation service and must be approved before migration; do not claim a plain unique index prevents interval overlap.

### Finance — 3 tables

| Bảng | Key fields and rules |
|---|---|
| `commission_rules` | scope/product, basis points, effective-from/to, version, state; no overlapping active intervals for the same scope; booking stores applied rule ID and rate/amount snapshot. |
| `financial_transactions` | append-only ledger entry, type/direction, amount VND, source typed FK to exactly one payment/refund/payout, occurred/posted time, correlation. |
| `payouts` | one unified payout lifecycle for Coach or Organizer, payee user FK, payee-role snapshot, gross/commission/net VND, period, status, approval/sent/provider reference and version. |

Separate `coach_payouts` and `organizer_payouts` are omitted because lifecycle and amount fields are identical; `payouts.payee_role_snapshot` distinguishes historical recipient type while FK keeps referential integrity. Calculate amounts with integer/basis-point rounding policy; ledger postings are idempotent and append-only. Effective commission change never rewrites past transaction snapshots.

### Notifications & System — 4 tables

| Bảng | Key fields and rules |
|---|---|
| `notifications` | recipient, type, title/body or safe template, at most one typed optional FK to course/enrollment/tournament/registration/match, read/created timestamps; bounded user inbox queries. No unchecked polymorphic resource FK. |
| `outbox_messages` | event name/version, aggregate ID, allow-listed JSON payload, created/available/published times, retries. Insert in same transaction as domain fact; publisher is idempotent. |
| `system_settings` | typed key, JSON value for genuinely flexible operational settings, version/updated-by/time. Financial policies stay in versioned policy/rule tables. |
| `idempotency_records` | actor, operation/scope, key, request hash, status, allow-listed response snapshot, expiry. Unique actor+operation+key. Never store raw secrets or uncontrolled resource references. |

## 3. Các constraint và index bắt buộc

| Constraint/index | Cách enforce |
|---|---|
| `users_normalized_email_uq` | Unique B-tree; normalize trim/lower in Application and store canonical value. |
| Role/status/amount/time checks | Named PostgreSQL CHECK; validators mirror checks for user-friendly errors. |
| `ux_coach_applications_pending_user` | Partial unique `ON coach_applications(user_id) WHERE status='PENDING'`. |
| `refresh_sessions_token_hash_uq` + current-family unique partial | Store SHA-256/HMAC of 256-bit random token, never plaintext; one unconsumed/unrevoked token per family. |
| Active enrollment uniqueness | Partial unique `(course_id,student_user_id)` while state holds or confirms seat. |
| Doubles team size/duplicate | FK+unique member rows, active participation index, deferred constraint trigger for 1/2 membership count; service checks roster eligibility. |
| Payment target exactly one | PostgreSQL CHECK on non-null typed target FKs; separate FK per target. |
| Policy and commission snapshot | Immutable version FK plus transaction-specific canonical snapshot/rate/amount columns; never update historical rows. |
| Match/set integrity | FK/check for local values; deferred trigger/service transaction validates same tournament/category, winner membership, set count and scoring rule. |
| Audit/ledger immutability | Runtime DB role granted INSERT/SELECT only for logs/ledger; append-only trigger as defense. Retention is policy, not cascade delete. |

Use indexes following query patterns: users role/status/created; sessions user+expiry and family; application status+created; course status/start, coach/status, area/level; enrollment course/state and student/created; tournament status/date and owner/status; category registration status; match tournament/round/time; notifications recipient/unread/created; outbox unpublished/available; ledger occurred/type. Add GIN only for a measured JSON search requirement.

## 4. Delete/update behavior

- Identity/profile/application links: `ON DELETE RESTRICT`. User deactivation is status, not delete. Audit actor FK may `SET NULL` only if a deletion/anonymization workflow is approved; the audit snapshot retains non-identifying actor ID string if needed.
- Session, payment, refund, enrollment, registrations, matches, ledger and payouts: `RESTRICT`; update of PKs `NO ACTION`.
- Course/session, tournament/category, registration/member, match/set: no cascade delete after any booking/entry/match exists. Draft-only cleanup is a separate explicit use case with relationship checks.
- Course or policy changes use status/version updates; historical transactions preserve snapshots.
- Blob/image keys are metadata only; deleting profile does not automatically delete external object data.

## 5. Transaction boundaries

| Use case | Transaction work |
|---|---|
| Student register | Normalize email; insert user + StudentProfile + audit/outbox; unique email resolves race. |
| Refresh | Lock current session; consume and insert successor; link replacement; replay revokes family and writes audit. |
| Coach approval | Lock application and user; verify pending Student; promote role/security version; create profile; set reviewer/time; revoke all refresh sessions; audit; commit together. |
| Coach rejection | Lock pending row; set rejection/reviewer/time/reason; keep Student; no CoachProfile; audit. |
| Organizer grant | Lock target user; update role/version; create OrganizerProfile; revoke sessions; audit atomically. |
| Course enrollment | Lock course row; validate status/deadline/capacity; snapshot price, fee, commission and cancellation policy; create enrollment and payment intent/idempotency row; commit. Call provider after commit via outbox/provider adapter. |
| Doubles registration | Lock category; validate two active CoachMate accounts and eligibility; reserve capacity/participants, store fee and cancellation snapshots, create payment intent; one transaction. |
| Payment webhook | Verify signature before DB transaction; insert unique provider event, transition transaction once, update target/ledger/outbox atomically; duplicate event returns prior result. |
| Refund | Lock payment+booking; evaluate stored policy snapshot; enforce remaining refundable amount; create refund/state+ledger/outbox; provider call after commit; reconcile provider result. |
| Match result | Lock match and bracket version; validate actor/score/scoring version; submit/confirm/publish transition, store sets/winner, progress bracket/outbox; rollback on any conflict. |
| Payout | Lock eligible ledger range/payee; calculate from immutable snapshots; create payout+ledger entries+outbox idempotently; provider transfer outside DB transaction and reconcile result. |

## 6. Table/feature omissions and decisions

- `ai_interactions` and `ai_usage_records`: omit for deterministic MVP; raw user prompts are not needed to compute answers. If a provider is later introduced, add versioned usage telemetry with consent/retention and no raw prompt by default.
- `coach_specialties`: decide between normalized taxonomy and fixed labels before coach search/filter; not required by current application profile approval.
- Referee identity: resource record, not a CoachMate login, until referee accounts are explicitly required.
- Tournament owner collaboration: one Organizer owner is v1 assumption; team/assignment table deferred.
- Email verification and password reset: not specified sufficiently; retain `email_verified_at` but do not treat unverified addresses as verified. Decide before public launch.
- Native simulated payment is a frontend demo only; real payment provider remains an external dependency and is not selected here.
