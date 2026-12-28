# Business Workflow Analysis

> **Phase 0 frontend workflow evidence.** The target backend transaction/sequence design is [06_BUSINESS_WORKFLOWS.md](06_BUSINESS_WORKFLOWS.md). This file describes existing demo behavior; where it differs, the confirmed Phase 1 target is explicit in [09_ARCHITECTURE_DECISIONS.md](09_ARCHITECTURE_DECISIONS.md).

Each flow below traces current UI/domain behavior. The **backend responsibility** column describes the server equivalent, not an implemented API. Main UI source files are listed alongside domain functions.

## Student

| Workflow | Current frontend sequence and state transition | Backend responsibility / missing behavior |
|---|---|---|
| Register/login | Current demo seeds a user and changes displayed role through AppShell; it is not authentication. | Public registration creates only a Student and StudentProfile in one transaction. Login uses stored credentials; role is read from the authenticated user record. The demo role switcher is not carried into the backend. |
| Apply to become Coach | No application/authentication flow exists in the frontend. | Student submits one pending application. Admin approval atomically changes role to Coach, creates CoachProfile, records reviewer/time, revokes prior sessions and writes audit. Rejection requires a reason, keeps Student role and history, and creates no CoachProfile. |
| Grant Organizer | No authenticated role-grant flow exists. | Admin alone grants Organizer and creates OrganizerProfile in the same transaction; audit and session revocation are required. |
| Profile | `/me/profile` loads current seeded student; edit name, phone, email, area and level; validates; saves `DemoState`. | Authenticated `/users/me` read/patch; validate email/phone server-side; audit preference changes. |
| Discover and favorite courses | `/courses` searches title/coach/venue, AND filters level/area/schedule/price, sorts; favorite IDs are a separate versioned local preference. Detail shows published course. | `GET /courses` query endpoint; favorites may be user-owned resources or omitted initially. Keep unlisted drafts inaccessible. |
| Recommendations | Marketplace invokes `recommendCourses(state,currentStudentId,3)`; explanation lists score criteria. | Authenticated recommendation endpoint or shared application service. Reuse current deterministic rule and test fixtures. |
| Enroll and simulated checkout | Detail → checkout form → review → `createCourseEnrollment`; validates; checks publication, duplicate and max seats; updates current student contact; records enrollment plus simulated completed payment; confirmation route shows record. | Transactionally reserve capacity and create an order/payment record. In production, external payment must be separate state transition. Prevent race with row lock/conditional update and idempotency key. |
| Personal activity/payments | `/me/courses`, `/me/tournaments`, `/me/payments` derive records for currentStudentId. | Read endpoints scoped to authenticated user, server paging. Payment history joins immutable order references. |
| Tournament registration | Detail → registration route → singles/doubles form and review → create pending registration and simulated completed payment; doubles needs partner name. | Validate event open/deadline/capacity, format and ownership; unique active registration; transactional seat/payment intent. Registration review and payment settlement coupling unresolved. |
| Match information | Student can view tournament bracket/detail through marketplace navigation; no student result edits. | Read-only bracket/match APIs, visibility policy before/after event. |
| Reviews/ratings | `reviewed`, coach rating aggregates and helpers exist, but no user-facing review-create route/flow found. | Keep read-only rating until policy/flow is approved. If added, unique review per eligible enrollment and server-computed aggregate. |
| Notifications | AppShell displays demo notification items and local read marks; not connected to business events. | Notification inbox and delivery should derive from persisted events. Define recipients/read retention first. |

## Coach

| Workflow | Current frontend sequence and state transition | Backend responsibility / missing behavior |
|---|---|---|
| Profile | `/coach/profile` edits name, bio, area and specialties for default demo coach. | `GET/PATCH /coaches/me`; authorize owner. Add coach-account identity relation. |
| Create/manage courses | `/coach/courses/new` validates and creates a published course immediately. Edit route only changes title/type/level/goal/curriculum/requirement/image; pricing, capacity and schedule stay locked. | Coach-owned create/update APIs. Whether new courses require moderation is an open policy; current UI publishes directly. Content uploads need object storage. |
| Schedule | `/coach/schedule` derives schedule from owned course fields; there are no independent session or attendance records. | No schedule table needed for current repeated course fields. Build session entities only after schedule/attendance needs are defined. |
| Students | `/coach/students` lists enrollments on coach courses. No coach approval transition or attendance action found. | Owner-filtered enrolment read. Do not add approval/attendance endpoints yet. |
| Enrollment forecast | Dashboard calls `forecastCoachCourses` over course, enrollment createdAt and start date. | Backend service computes current algorithm; needs historical registration timestamps. Return probability/projection plus explanation. |
| Revenue/dashboard | Dashboard and revenue view derive stored enrollment amount/commission and active subscriptions. | Scope by coach ID from authenticated claims; use ledger/payment snapshots and explicitly define payout/accounting lifecycle. |
| Coach Pro | Subscribe creates one-month active subscription and simulated payment; prior active subscriptions become inactive. Cancel marks active records false. | Subscription/billing lifecycle is not established. Model only after interval, renewal, refund and cancellation policies are decided. |

## Organizer

| Workflow | Current frontend sequence and state transition | Backend responsibility / missing behavior |
|---|---|---|
| Create tournament | `/organizer/tournaments/new` submits format, level, venue, date/deadline, fee, caps, court count, prize/rules and cost plan. | Validate timezone/deadline, nonnegative costs, min/max and ownership. Persist draft/publish lifecycle only if agreed. |
| Manage registrations | Tournament detail lists registrations. Organizer approves pending or rejects pending; rejection marks demo payment refunded and frees a slot. | Authorize assigned organizer. Record transition and refund as separate auditable events. Real refund success cannot be assumed. |
| Generate bracket | Choose AI or classic; pending entries block finalization. AI function requires >=2 approved registrations and available court/referee. Creates bracket and matches; AI scheduling uses skill, clubs and configured tournament courts. | Lock tournament/entries, validate state, persist generation as one transaction; protect against simultaneous generation. Store mode and snapshot inputs for reproducibility. |
| Manage courts/referees | Operations page creates/edits/deletes court/referee; deletion blocked when referenced by scheduled match. | Resource CRUD, uniqueness by venue/court number, foreign keys/restrict deletes. Phone/contact access policy. |
| Schedule/matches | Schedule page reads generated match time/court/referee; no independent manual reschedule UI found. | No reschedule endpoint until workflow and conflict semantics approved. Validate overlapping court/referee allocations on save. |
| Results/progression | Organizer records score; tied result rejected; domain selects winner and propagates winner to next match; standings derive from elimination. | Validate match is active, participants and result policy, use optimistic concurrency to avoid overwrites; audit score changes. |
| Reports/economics | Tournament list/detail derives economics from the cost plan and registrations. | Return calculated values from one tested service; reconcile with actual payments/expenses before production use. |

## Admin

| Workflow | Current frontend sequence and state transition | Backend responsibility / missing behavior |
|---|---|---|
| User management | Account directory is composed from built-in demo accounts plus coach/student profiles; changes set LocalStorage role/status overrides. | Store accounts/roles and audit changes. Define role multiplicity and suspended-user semantics. Enforce all access server-side. |
| Coach/student management | Dedicated directory routes read those composed records. No separate delete operation found. | Profile moderation and privacy access are open decisions. |
| Course moderation | Admin sets course `published`, `draft` or `archived`; historical enrollment/payment values are retained. | Moderation endpoint with authorized actor, reason and audit record. Define whether coaches can republish. |
| Transactions/reporting | Admin reads simulated payments and deterministic finance/funnel totals. | Real ledger, refunds, reconciliations and report period definitions need approved accounting policy. |
| Settings | Admin changes commission, payment fee, Coach Pro monthly price and assumption-validation states. | Validate settings and effective date. Snapshot applicable values at transaction time. Separate business assumptions from production config. |
| Activity | Local list receives actions and is capped at 80. | Append-only audit event store for security-significant actions; UI activity feed can be derived. |

## Cross-flow state transitions

```mermaid
stateDiagram-v2
  [*] --> CoursePublished
  CoursePublished --> Enrolled: student confirms demo checkout
  CoursePublished --> CourseFull: max capacity reached
  Enrolled --> Completed: demo completion flag (no workflow found)
  Completed --> Reviewed: review state field exists (write UI not found)
```

```mermaid
stateDiagram-v2
  [*] --> RegistrationPending: student submits demo registration
  RegistrationPending --> RegistrationApproved: organizer approves
  RegistrationPending --> RegistrationRejected: organizer rejects
  RegistrationRejected --> RegistrationPending: student retries
  RegistrationApproved --> Bracketed: organizer finalizes all approvals
  Bracketed --> MatchRecorded: organizer submits score
  MatchRecorded --> WinnerAdvanced: bracket propagation
```

The state diagrams describe demo transitions, not the recommended real-payment lifecycle. A real payment needs explicit pending/authorized/settled/failed/refunded states and provider reconciliation.
