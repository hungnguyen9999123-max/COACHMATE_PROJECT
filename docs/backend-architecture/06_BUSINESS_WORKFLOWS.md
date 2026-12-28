# CoachMate Backend — Business Workflows & Transaction Boundaries

## 1. Student registration

**Actor/preconditions:** Public visitor; valid name/email/password and acceptable rate. DTO has no role/status permission fields.

```mermaid
sequenceDiagram
  actor S as Student
  participant API
  participant App as Registration Use Case
  participant DB as PostgreSQL
  S->>API: POST /auth/register
  API->>App: Validated request + anonymous actor context
  App->>App: Normalize email; assign STUDENT/ACTIVE
  App->>DB: BEGIN; insert user + student profile + audit/outbox
  DB-->>App: Commit or normalized-email unique conflict
  App-->>API: 201 Student profile or duplicate conflict
  API-->>S: Safe response; no password hash
```

**Transaction:** user + StudentProfile + audit/event; rollback on any failure. **Race:** concurrent same email resolves at unique index; never rely only on pre-query. **Alternate:** policy may require email verification; state transition remains open until delivery/activation policy is approved.

## 2. Coach application approval/rejection

**Actor/preconditions:** Applicant is active Student; Admin reviews a pending application. Maximum one PENDING per user.

```mermaid
sequenceDiagram
  actor ST as Student
  actor AD as Admin
  participant API
  participant DB as PostgreSQL
  ST->>API: POST /coach-applications {bio,area}
  API->>DB: Transaction insert PENDING application
  DB-->>ST: Application ID/status
  AD->>API: POST /admin/coach-applications/{id}/approve
  API->>DB: BEGIN; SELECT application + user FOR UPDATE
  API->>DB: Assert PENDING and user role STUDENT
  API->>DB: Promote user, create CoachProfile, set reviewer/time
  API->>DB: Revoke refresh sessions, increment security_version
  API->>DB: Insert audit + outbox; COMMIT
  DB-->>AD: Coach + approved application
  opt Rejection path
    AD->>API: POST /admin/coach-applications/{id}/reject {reason}
    API->>DB: Lock pending row; reject with reviewer/time/reason; audit; COMMIT
    DB-->>AD: Student remains Student; no CoachProfile
  end
```

**Approval transaction tables:** `users`, `coach_applications`, `coach_profiles`, `refresh_sessions`, `audit_logs`, `outbox_messages`. **Rejection:** application, audit and outbox only; user stays Student. **Race:** lock/row version plus partial unique; only one Admin can decide. Second decision gets 409. Failure creating profile rolls back role promotion and application decision together.

## 3. Login and refresh-token rotation

**Actor/preconditions:** Account credentials valid and status active; refresh cookie protected by CSRF.

```mermaid
sequenceDiagram
  actor B as Browser
  participant API
  participant Identity as Identity Service
  participant DB as PostgreSQL
  B->>API: POST /auth/login {email,password}
  API->>Identity: Normalize + verify adaptive password hash
  Identity->>DB: Read user, role/status/security_version
  DB-->>Identity: Account projection
  Identity-->>B: Short-lived access JWT + HttpOnly refresh cookie
  B->>API: POST /auth/refresh with cookie + CSRF
  API->>DB: Lock session by token_hash
  alt Valid current session
    API->>DB: Consume old + insert successor + link + COMMIT
    API-->>B: New JWT + successor cookie
  else Reuse detected
    API->>DB: Revoke active family + security audit + COMMIT
    API-->>B: 401 generic session invalid
  end
```

**Transaction:** rotate token row under lock; unique hash/current-family partial index. **Alternate:** expired/revoked/suspended returns 401 and clears cookie. Login starts a new family. Parallel refresh race yields one success. Logout-all revokes all sessions and increments security version.

## 4. Course creation and fixed sessions

**Actor/preconditions:** Authenticated Coach owns the course. Create draft with title, learning outcomes, level, price, capacity, venue/timezone, fixed course session rows and requirements.

```mermaid
sequenceDiagram
  actor C as Coach
  participant API
  participant App as Course Use Case
  participant DB as PostgreSQL
  C->>API: POST /coaches/me/courses + session schedule
  API->>App: Coach actor from claims + validated DTO
  App->>DB: BEGIN; insert draft Course and ordered CourseSessions
  App->>DB: Validate sequence/date/time/capacity and ownership
  App->>DB: Audit event; COMMIT
  DB-->>C: Draft course
  C->>API: POST /coaches/me/courses/{id}/publish
  API->>DB: Check owner, required fields/sessions, optimistic version
  DB-->>C: Published course or state conflict
```

**Transaction:** Course + all fixed `course_sessions` + audit. There is no arbitrary per-student coach slot booking. Course edits after enrollment must not rewrite past fee/schedule snapshots; schedule changes after registration require explicit policy and notification workflow.

## 5. Course enrollment and seat reservation

**Actor/preconditions:** Student active; published course; fixed sessions available; course not full; no active duplicate enrollment.

```mermaid
sequenceDiagram
  actor S as Student
  participant API
  participant DB as PostgreSQL
  participant P as Payment Adapter
  S->>API: POST /courses/{id}/enrollments + idempotency key
  API->>DB: BEGIN; lock course row FOR UPDATE
  API->>DB: Check publication, capacity, active duplicate and current policies
  API->>DB: Insert enrollment + price/fee/commission/policy snapshot + payment intent
  API->>DB: Audit/outbox; COMMIT
  API-->>S: Awaiting payment/enrollment status
  API->>P: Start provider action after commit (if provider selected)
  P-->>API: Provider event later
  API->>DB: Verify event and transition idempotently
```

**Transaction:** seat reservation, enrollment, snapshots, idempotency record and outbox. **Race:** same course row lock serializes capacity checks; partial unique active enrollment blocks duplicate. If payment fails/expires, transition and release seat atomically. Payment redirect is never settlement evidence.

## 6. Tournament creation and singles/doubles registration

**Actor/preconditions:** One owning Organizer creates tournament/categories/scoring policy/resources. Student registers in an open category before deadline. Only Singles/Doubles formats exist.

```mermaid
sequenceDiagram
  actor O as Organizer
  actor S as Student
  participant API
  participant DB as PostgreSQL
  O->>API: POST /organizer/tournaments with categories
  API->>DB: BEGIN; insert tournament + categories + scoring rule versions
  API->>DB: Audit/outbox; COMMIT
  S->>API: POST /tournaments/{id}/registrations {categoryId,memberUserIds}
  API->>DB: BEGIN; lock category row
  API->>DB: Validate open/deadline/capacity/registered active member accounts
  API->>DB: Insert registration + member rows + fee/policy snapshots
  API->>DB: Insert payment intent/idempotency + audit; COMMIT
  DB-->>S: Pending registration summary
```

**Singles invariant:** exactly one account ID. **Doubles invariant:** exactly two distinct active CoachMate account IDs (no name-only partner). The DB enforces FKs, unique member per registration/category and active participation; a deferred constraint trigger validates 1/2 member cardinality against category format. Application validates eligibility and locks category for capacity. Duplicate/retry uses unique active membership plus idempotency. On rejection/cancel, update membership reservation state and payment/refund workflow in one transaction; preserve historical rows.

## 7. Payment and refund

**Actor/preconditions:** Payment provider not yet selected; refund policy version was snapshotted when the booking was made.

```mermaid
sequenceDiagram
  actor A as Authorized actor
  participant API
  participant DB as PostgreSQL
  participant PSP as Provider Adapter
  API->>DB: Commit pending payment intent with exact typed payable FK
  API->>PSP: Create/authorize provider action after commit
  PSP-->>API: Signed webhook event
  API->>API: Verify signature, timestamp, provider ID and amount
  API->>DB: BEGIN; insert deduplicated event; lock payment and payable
  API->>DB: Transition payment/booking + ledger + outbox; COMMIT
  A->>API: Request cancellation/refund
  API->>DB: Lock payment + booking; evaluate immutable policy snapshot
  API->>DB: Insert refund request + ledger intent + outbox; COMMIT
  API->>PSP: Submit refund outside DB transaction
  PSP-->>API: Refund result event
  API->>DB: Idempotently finalize refund and booking state
```

**Failure path:** signature invalid is rejected without changing payment; duplicate provider event returns prior outcome; provider timeout leaves retryable pending state; refund amount is bounded by captured amount minus successful refunds. Financial ledger never deletes/rewrites historical credit; refund posts a compensating entry.

## 8. Match scheduling, score confirmation and publication

**Actor/preconditions:** Organizer owns event; category entries approved; court/referee active; scoring version fixed for the match.

```mermaid
sequenceDiagram
  actor O as Organizer
  actor R as Referee/authorized official
  participant API
  participant DB as PostgreSQL
  O->>API: Schedule match with court/referee/time range
  API->>DB: Lock tournament schedule version; validate overlaps
  API->>DB: Save schedule; commit or return conflict
  R->>API: Submit set scores with rowVersion
  API->>DB: Lock match/bracket; validate scoring rule and participants
  API->>DB: Save sets + RESULT_SUBMITTED; commit
  R->>API: Confirm result (if submitter/confirm separation enabled)
  API->>DB: Validate submitted result; set CONFIRMED
  O->>API: Publish result
  API->>DB: Lock bracket; set PUBLISHED/winner; progress next slot once; outbox; commit
```

**Alternate:** invalid set count/score, participant mismatch, stale row version or court/referee time overlap returns 400/409 with no partial match/next-round writes. Bye is a separate no-score state and advances the single real entrant. Publication is an explicit authorized transition, not automatic on score entry.

## 9. Commission calculation and payout

**Actor/preconditions:** Admin configures effective-dated commission rule; an enrollment/registration snapshots applicable rate. Finance policy defines eligible/settled records and payout approval.

```mermaid
sequenceDiagram
  actor AD as Admin/Finance
  participant API
  participant DB as PostgreSQL
  participant Pay as Payout Adapter
  AD->>API: Create commission rule with effective range
  API->>DB: Serialize scope; reject overlapping effective intervals
  API->>DB: Insert immutable new rule version + audit
  API-->>AD: Rule version
  AD->>API: Generate payout batch for period
  API->>DB: Lock eligible ledger range/payees; calculate from snapshots
  API->>DB: Insert payout + immutable ledger entries + idempotency/outbox; commit
  AD->>API: Approve payout under separation policy
  API->>Pay: Initiate transfer after DB commit
  Pay-->>API: Transfer result
  API->>DB: Reconcile payout state and ledger/outbox idempotently
```

**Race/control:** unique idempotency and ledger source FKs prevent double generation; effective rule interval is protected with exclusion constraint/serialized update. Failed transfer remains retryable/reconcilable; `PAID` is set only from verified provider result or a separately audited manual settlement process.

## 10. Transaction/concurrency summary

| Risk | PostgreSQL control | Application control |
|---|---|---|
| Duplicate email/application | Unique normalized email; partial unique pending application | Normalize and map unique conflict to stable 409 |
| Refresh replay/parallel rotate | Token hash unique, family current index, row lock | Detect reuse, revoke family, audit |
| Course overbooking | Course row lock plus state/FK/check/index | Read active seats and insert in same transaction |
| Duplicate/capacity tournament entry | Unique active membership and member rows; category lock | Validate membership count, deadline and capacity |
| Payment webhook replay | Unique provider event and idempotency keys | Verify signature, transition state once |
| Refund overrun | Payment/refund constraints and locked source transaction | Recalculate remaining amount under lock |
| Schedule overlap | GiST exclusion on time range/resource; FK | Lock tournament schedule and return conflict |
| Bracket/result racing | Match row version and transaction | Lock match/bracket version; progress exactly once |
| Commission interval overlap | Exclusion or lock+check | Serialize Admin changes by product/scope |
| Payout double run | Unique idempotency + immutable ledger source | Deterministic period/payee run and reconciliation |
