# API Specification (Proposed v1)

> **Earlier proposed contract.** The Phase 1 API catalog is [05_API_DESIGN.md](05_API_DESIGN.md). It records route differences from this proposal instead of silently changing this file. Do not implement both shapes; confirm canonical routes and reconcile this specification before Phase 2.

This is a contract proposal inferred from current routes and domain functions. It is not implemented. All JSON uses camelCase. Authenticated identity and role come from bearer token; clients never choose `actorUserId`. Money is integer VND. Paginated lists use `{ items, page, pageSize, totalCount }`. Error responses use RFC 9457-style `ProblemDetails` plus stable `code`.

## Shared errors

| HTTP | Code examples | Meaning |
|---|---|---|
| 400 | `validation_failed`, `invalid_transition` | Invalid DTO or state transition |
| 401 | `invalid_credentials`, `token_expired` | No valid authentication |
| 403 | `forbidden`, `resource_not_owned` | Role/ownership denied |
| 404 | `resource_not_found` | Missing or not visible resource |
| 409 | `duplicate_enrollment`, `capacity_reached`, `registration_closed`, `bracket_exists`, `concurrency_conflict` | Current state prevents operation |
| 422 | `payment_rejected`, `schedule_conflict` | Valid request cannot be completed |
| 429 | `rate_limited` | Request limit exceeded |

## Auth

| Method/URL | Access and purpose | Request / response | Validation/errors |
|---|---|---|---|
| `POST /api/v1/auth/login` | Public; obtain tokens | `{ email,password }` → `{ accessToken,expiresIn,refreshToken, user }` | Required valid email/password; generic 401; rate-limited. |
| `POST /api/v1/auth/refresh` | Refresh token | `{ refreshToken }` → rotated token pair | Single-use rotation; reused/revoked/expired token returns 401 and revokes family. |
| `POST /api/v1/auth/logout` | Authenticated | `{ refreshToken }` → 204 | Revoke current token; idempotent. |
| `GET /api/v1/auth/me` | Authenticated | none → `{ id,name,email,role,accountStatus }` | 401 if invalid. Exactly one current role. |
| `POST /api/v1/auth/register` | Public Student registration | `{ name,email,password,phone?,area?,skillLevel? }` → Student user/profile and token result per auth response policy | No role field is accepted. Creates `STUDENT` and StudentProfile atomically. Duplicate normalized email is 409; rate-limited. Email verification is not part of this initial slice. |

## Users and profiles

| Method/URL | Access/purpose | Request → response | Validation/errors |
|---|---|---|---|
| `GET /api/v1/users/me` | Any user; own profile | none → user/profile DTO | 401. |
| `PATCH /api/v1/users/me/student-profile` | Student; own contact/preferences | `{ name,phone,email,area,skillLevel }` → profile | Name required; phone format; optional email valid; 403 wrong role. |
| `GET /api/v1/coaches/{coachId}` | Public/Student; coach summary | none → public coach + rating summary | Publish/privacy policy. |
| `PATCH /api/v1/coaches/me` | Coach | `{ name,bio,area,specialties[] }` → coach profile | Name/area required; deduplicate specialties; own profile only. |
| `GET /api/v1/admin/users` | Admin; search accounts | `?role&status&q&page&pageSize` → page | Enum/page caps; Admin policy. |
| `PATCH /api/v1/admin/users/{userId}/status` | Admin; suspend/reactivate account | `{ status,reason,rowVersion }` → user summary | Reason required; audit; invalidate active sessions on suspension; enforce self-lockout policy. |
| `POST /api/v1/admin/users/{userId}/organizer-role` | Admin; grant Organizer | `{ contactEmail?,contactPhone?,reason,rowVersion }` → user + OrganizerProfile | Admin only; valid source role/state; atomic profile/role/session/audit changes; 409 if already granted or concurrent update. |

## Coach applications

| Method/URL | Access/purpose | Request → response | Validation/errors |
|---|---|---|---|
| `POST /api/v1/coaches/me/applications` | Authenticated Student applies to become Coach | `{ bio,area }` → application summary | Current role must be Student; one pending application maximum; no CoachProfile before approval. |
| `GET /api/v1/coaches/me/applications` | Student; own application history | `?page&pageSize` → page | Own records only. |
| `GET /api/v1/admin/coach-applications` | Admin review queue/history | `?status&page&pageSize` → page with applicant summary | Admin only; do not expose password/session data. |
| `POST /api/v1/admin/coach-applications/{applicationId}/approve` | Admin approves pending application | `{ rowVersion }` → Coach user/profile and approved application | Lock application/user; only pending Student; atomically promote role, create CoachProfile, revoke refresh sessions and audit; 409 on concurrent/stale review. |
| `POST /api/v1/admin/coach-applications/{applicationId}/reject` | Admin rejects pending application | `{ reason,rowVersion }` → rejected application | Non-empty reason required; atomically retain Student role, store reviewer/time/reason and audit; no CoachProfile. |

## Courses and schedules

| Method/URL | Access/purpose | Request → response | Validation/errors |
|---|---|---|---|
| `GET /api/v1/courses` | Public/Student browse | `?q&level&area&scheduleType&maxPrice&type&sort&page&pageSize` → page of course cards | Only published; AND filters; query/page bounds. Public visibility policy. |
| `GET /api/v1/courses/{courseId}` | Public/Student detail | none → course + coach + capacity summary | 404 for missing/nonpublished. |
| `POST /api/v1/coaches/me/courses` | Coach create | Course create DTO → course | Title, price >=0, `1 <= min <= max`; dates/enum; current UI publishes immediately, moderation policy open. |
| `PATCH /api/v1/coaches/me/courses/{courseId}` | Owner coach content edit | `{ title,type,level,goal,curriculum,requirement,coverImageUrl }` → course | Ownership and field validation. Pricing/schedule/capacity excluded from current edit flow. |
| `PATCH /api/v1/admin/courses/{courseId}/status` | Admin moderation | `{ status,reason }` → course | `published|draft|archived`; preserve history; status transition policy. |
| `GET /api/v1/coaches/me/courses` | Coach; owned list | `?status&page&pageSize` → page | Scope to authenticated coach. |

## Enrollments and student activity

| Method/URL | Access/purpose | Request → response | Validation/errors |
|---|---|---|---|
| `POST /api/v1/courses/{courseId}/enrollments` | Student start course enrollment | `{ name,phone,email?,paymentMethod,idempotencyKey }` → `{ enrollment,paymentOrder }` | Published course, contact valid, no duplicate, capacity transaction; 409 full/duplicate. A real payment is not implied. |
| `GET /api/v1/students/me/enrollments` | Student own courses | `?status&page&pageSize` → enrollment/course list | Own only. |
| `GET /api/v1/coaches/me/enrollments` | Coach own students | `?courseId&q&page&pageSize` → enrollment + student projection | Course ownership. |
| `GET /api/v1/enrollments/{id}` | Student owner / course coach / Admin | none → enrollment detail | 403/404 ownership policy. |
| `GET /api/v1/students/me/payments` | Student payment history | `?page&pageSize` → payment DTO page | Own payer only, no credential data. |
| `POST /api/v1/enrollments/{id}/cancel` | **Do not implement until cancellation/refund policy is approved.** | No current frontend flow. |
| `POST /api/v1/enrollments/{id}/reviews` | **Do not implement until review UI/eligibility is approved.** | No current route/action. |

## Payments

| Method/URL | Access/purpose | Request → response | Validation/errors |
|---|---|---|---|
| `POST /api/v1/payment-orders/{id}/confirm` | Authenticated payer; only with chosen provider protocol | provider-specific confirmation → payment state | No client claim may mark a real payment complete. Verify server/provider state. |
| `POST /api/v1/webhooks/payments/{provider}` | Provider callback, signature-authenticated | provider event → 2xx acknowledgement | Verify signature, timestamp/replay, idempotency and amount/reference. This is a future integration. |
| `POST /api/v1/admin/payments/{id}/refunds` | Admin/authorized Organizer based on ownership | `{ amount,reason,idempotencyKey }` → refund | Policy, settled payment, remaining refundable amount; provider state reconciled. |
| `GET /api/v1/admin/payments` | Admin | `?status&kind&from&to&page&pageSize` → page | Admin; no card/token secrets. |

Current frontend simulated checkout should be represented as an explicitly separate demo adapter if demo and backend coexist. Never call a “confirm” endpoint that trusts the browser to create real completed funds.

## Tournaments, entries, bracket, matches and results

| Method/URL | Access/purpose | Request → response | Validation/errors |
|---|---|---|---|
| `GET /api/v1/tournaments` | Public/Student discovery | `?status&format&level&area&from&to&page&pageSize` → page | Public visibility and dates policy. |
| `GET /api/v1/tournaments/{id}` | Public/Student detail | none → tournament/capacity/bracket summary | 404 hidden/missing. |
| `POST /api/v1/organizer/tournaments` | Organizer create | `{ name,format,level,date,venue,fee,registrationDeadline,minRegistrations,maxRegistrations,courtCount,prize,rules,costPlan }` → tournament | Nonnegative money, limits, date/deadline, ownership. |
| `GET /api/v1/organizer/tournaments` | Organizer own tournaments | `?status&page&pageSize` → page | Scope by assigned organizer. |
| `PATCH /api/v1/organizer/tournaments/{id}` | Organizer owner | allowed mutable fields + `rowVersion` → tournament | State and capacity changes after entry require policy. |
| `POST /api/v1/tournaments/{id}/registrations` | Student create singles/doubles entry | `{ participantName,partnerName?,skillLevel?,club?,paymentMethod,idempotencyKey }` → `{ registration,paymentOrder }` | Open/deadline/capacity, doubles partner required, unique active entry. Atomic. |
| `GET /api/v1/students/me/tournament-registrations` | Student own entries | `?status&page&pageSize` → page | Own only. |
| `GET /api/v1/organizer/tournaments/{id}/registrations` | Organizer owner | `?reviewStatus&q&page&pageSize` → page | Owner only. |
| `POST /api/v1/organizer/tournaments/{id}/registrations/{registrationId}/approve` | Organizer owner | `{ rowVersion }` → registration | Pending only, capacity/state check. |
| `POST /api/v1/organizer/tournaments/{id}/registrations/{registrationId}/reject` | Organizer owner | `{ reason,rowVersion }` → registration/refund state | Pending only; refund behavior depends on provider/policy. |
| `POST /api/v1/organizer/tournaments/{id}/brackets` | Organizer owner; generate bracket | `{ mode:"ai"|"classic",rowVersion }` → bracket and match summary | All entries reviewed, at least 2 approved, venue court/referee available; idempotent/revision conflict. |
| `GET /api/v1/tournaments/{id}/brackets/current` | Public/participant/Organizer depending policy | none → rounds/matches | Visibility policy. |
| `PATCH /api/v1/organizer/matches/{matchId}/score` | Organizer owner | `{ scoreA,scoreB,rowVersion }` → match + propagated bracket version | Match active, participants valid, no tie; detailed badminton score validation remains an open decision. |
| `GET /api/v1/tournaments/{id}/matches` | Public/participant/Organizer | `?round&status&page&pageSize` → page | Visibility policy. |
| `GET /api/v1/tournaments/{id}/standings` | Public/participant/Organizer | none → ranking/placement | Derive from recorded bracket results. |
| `POST/PATCH/DELETE /api/v1/organizer/courts...` | Organizer | court DTO | Unique court within venue; scheduled references restrict delete. |
| `POST/PATCH/DELETE /api/v1/organizer/referees...` | Organizer | referee DTO | Scheduled references restrict delete; protect personal phone. |

## AI endpoints

| Method/URL | Access/purpose | Request → response | Validation/errors |
|---|---|---|---|
| `POST /api/v1/ai/assistant/queries` | Authenticated role-aware assistant | `{ question,pageContext? }` → `{ intent,text,actions[],chips[] }` | Trim/length limit; intent catalog and all data scoped by claims. No LLM requirement. |
| `GET /api/v1/students/me/course-recommendations` | Student only | `?limit=1..3` → course summary, score, reason breakdown | Own profile/eligible courses. Exclude drafts/full/enrolled. |
| `GET /api/v1/coaches/me/course-forecasts` | Coach only | none or `?courseId` → forecast DTOs | Own courses and enrollments only. |
| `GET /api/v1/tournaments/{id}/matches/{matchId}/prediction` | Public/participant/Organizer policy | none → Elo probabilities, confidence, reason, algorithm version | Existing tournament access; target match must have two participants and not be bye. |

Bracket creation is the tournament scheduling endpoint. Pairing must not be exposed as an unrestricted side-effect-free public call that leaks registration data.

## Notifications, admin reports and configuration

| Method/URL | Access/purpose | Request → response | Validation/errors |
|---|---|---|---|
| `GET /api/v1/notifications/me` | Authenticated inbox | `?unreadOnly&page&pageSize` → page | Own recipient only. |
| `PATCH /api/v1/notifications/{id}/read` | Recipient | `{ read:true }` → notification | Own only, idempotent. |
| `POST /api/v1/notifications/me/read-all` | Recipient | none → `{ updatedCount }` | Own only. |
| `GET /api/v1/admin/reports/summary` | Admin | `?from&to` → financial/funnel summary | Define timezone and period semantics; preserve financial formulas/snapshots. |
| `GET /api/v1/admin/activity` | Admin | `?actor&action&resource&from&to&page&pageSize` → audit page | Audit permissions, bounded filters. |
| `GET /api/v1/admin/settings` | Admin | none → settings and effective date | Admin. |
| `PATCH /api/v1/admin/settings` | Admin | `{ commissionPercent,paymentFeePercent,coachProMonthlyPrice,rowVersion }` → settings | Bounds and effective time; never rewrite past transaction snapshots. |
| `PATCH /api/v1/admin/assumptions/{key}` | Admin | `{ status,notes? }` → validation record | Known assumption and allowed status. |

## Representative JSON

Course search:

```http
GET /api/v1/courses?q=co%20ban&level=C%C6%A1%20b%E1%BA%A3n&area=Qu%E1%BA%ADn%207&page=1&pageSize=12
```

```json
{
  "items": [{
    "id": "4f8c0a3e-0000-4000-8000-000000000001",
    "title": "Cầu lông nền tảng",
    "coach": { "id": "4f8c0a3e-0000-4000-8000-000000000002", "name": "Demo Coach" },
    "level": "Cơ bản",
    "area": "Quận 7",
    "price": 1200000,
    "availableSeats": 4,
    "status": "published"
  }],
  "page": 1,
  "pageSize": 12,
  "totalCount": 1
}
```

Course enrollment request (an order is not proof of settled payment):

```json
{
  "name": "Nguyễn An",
  "phone": "0901234567",
  "email": "an@example.vn",
  "paymentMethod": "momo",
  "idempotencyKey": "client-generated-unique-value"
}
```

```json
{
  "enrollment": { "id": "7a8c0a3e-0000-4000-8000-000000000001", "courseId": "4f8c0a3e-0000-4000-8000-000000000001", "status": "awaiting_payment" },
  "paymentOrder": { "id": "8b8c0a3e-0000-4000-8000-000000000001", "amount": 1200000, "currency": "VND", "status": "pending", "simulated": false }
}
```

Assistant:

```json
{ "question": "Tìm lớp Quận 7 dưới 2 triệu", "pageContext": { "type": "course-list" } }
```

```json
{
  "intent": "tim-khoa-hoc",
  "text": "Các khóa phù hợp với khu vực và ngân sách của bạn…",
  "actions": [{ "label": "Xem khóa học", "url": "/courses/4f8c0a3e-0000-4000-8000-000000000001" }],
  "chips": ["Lớp cuối tuần", "Lịch học của tôi"]
}
```

Responses must omit private participant phone/email data unless the caller is authorized to see it. Replace illustrative text/UUIDs with generated identifiers and actual approved DTO fields in implementation.
