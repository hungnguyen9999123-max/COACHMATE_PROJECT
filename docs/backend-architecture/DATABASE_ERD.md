# CoachMate ERD

> **Superseded target ERD:** use [03_DATABASE_ERD.dbml](03_DATABASE_ERD.dbml), aligned with [02_DATABASE_DESIGN.md](02_DATABASE_DESIGN.md). This Mermaid diagram is the earlier Identity/Profile and module overview.

These Mermaid diagrams are retained as an earlier Phase 0 overview, not the full current target schema. The canonical importable schema is `03_DATABASE_ERD.dbml`; its decisions are explained in `02_DATABASE_DESIGN.md`. Sprint 1 implementation remains the seven Identity/Profile tables in the approved initial slice. `||` means exactly one, `o|` zero or one, `|{` one or more, and `o{` zero or more.

## Sprint 1: Identity and profiles

```mermaid
erDiagram
  USERS ||--o{ REFRESH_SESSIONS : owns
  USERS ||--o| STUDENT_PROFILES : has
  USERS ||--o| COACH_PROFILES : has
  USERS ||--o| ORGANIZER_PROFILES : has
  USERS ||--o{ COACH_APPLICATIONS : submits
  USERS o|--o{ COACH_APPLICATIONS : reviews
  USERS o|--o{ AUDIT_LOGS : acts
```

The profile tables are role-specific and one-to-one. A promoted Coach retains their Student profile. A Coach profile is created only in the approval transaction. A pending application has no reviewer; approval/rejection requires a reviewer and timestamp. System/bootstrap audit entries may have a null actor.

## Courses and enrollments (future sprint)

```mermaid
erDiagram
  COACH_PROFILES ||--o{ COACH_SPECIALTIES : lists
  COACH_PROFILES ||--o{ COURSES : owns
  COURSES ||--o{ COURSE_SESSIONS : schedules
  COURSES ||--o{ COURSE_ENROLLMENTS : accepts
  STUDENT_PROFILES ||--o{ COURSE_ENROLLMENTS : joins
```

The current frontend stores course schedule fields on Course; `COURSE_SESSIONS` is a future normalized extension.

## Payments and finance (future sprint)

```mermaid
erDiagram
  USERS ||--o{ PAYMENT_TRANSACTIONS : pays
  PAYMENT_TRANSACTIONS ||--o{ PAYMENT_WEBHOOK_EVENTS : receives
  PAYMENT_TRANSACTIONS ||--o{ REFUNDS : may_refund
  PAYMENT_TRANSACTIONS ||--o{ COURSE_ENROLLMENTS : funds
  PAYMENT_TRANSACTIONS ||--o{ TOURNAMENT_REGISTRATIONS : funds
  USERS ||--o{ COACH_PAYOUTS : receives
  USERS ||--o{ ORGANIZER_PAYOUTS : receives
  TOURNAMENTS o|--o{ ORGANIZER_PAYOUTS : settles
  COMMISSION_RULES ||--o{ COURSE_ENROLLMENTS : snapshots
  PAYMENT_TRANSACTIONS ||--o{ FINANCIAL_TRANSACTIONS : records
```

The final design must use typed nullable foreign keys or a shared payable/order entity for payment targets. Do not rely only on a polymorphic `(reference_type, reference_id)` pair. Commission values are snapshotted at enrollment/payment time.

## Tournaments and matches (future sprint)

```mermaid
erDiagram
  USERS ||--o{ TOURNAMENTS : organizes
  TOURNAMENTS ||--o{ TOURNAMENT_CATEGORIES : contains
  TOURNAMENTS ||--o{ TOURNAMENT_REGISTRATIONS : receives
  TOURNAMENT_CATEGORIES o|--o{ TOURNAMENT_REGISTRATIONS : categorizes
  TOURNAMENT_REGISTRATIONS ||--|{ TOURNAMENT_REGISTRATION_MEMBERS : contains
  TOURNAMENTS ||--o{ MATCHES : schedules
  TOURNAMENT_CATEGORIES o|--o{ MATCHES : groups
  TOURNAMENT_REGISTRATION_MEMBERS o|--o{ MATCHES : participant_a
  TOURNAMENT_REGISTRATION_MEMBERS o|--o{ MATCHES : participant_b
  TOURNAMENT_REGISTRATION_MEMBERS o|--o{ MATCHES : winner
  COURTS o|--o{ MATCHES : assigned
  MATCHES ||--o{ MATCH_SETS : scores
```

Match participants, winner and court can be null for a bye or unscheduled match. Doubles members may include a display-name-only partner; identity linking remains an explicit future policy decision. Referee assignment requires a referee model before it can be represented as an FK.

## Notifications, audit and AI records (future sprint)

```mermaid
erDiagram
  USERS ||--o{ NOTIFICATIONS : receives
  USERS o|--o{ AUDIT_LOGS : performs
  USERS o|--o{ AI_INTERACTIONS : requests
  AI_INTERACTIONS ||--o{ AI_USAGE_RECORDS : measures
```

Audit rows are retained independently of user/profile lifecycle. AI history and usage are optional: current deterministic client-side algorithms do not require backend AI tables. Do not store raw prompts by default.
