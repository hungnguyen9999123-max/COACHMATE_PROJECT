# CoachMate Backend — API Design (đề xuất v1)

## 1. Quy ước chung

- Base path `/api/v1`; JSON camelCase; UUID route IDs; UTC ISO-8601 timestamps; amounts are integer VND.
- Controllers, explicit DTOs, no EF entities in request/response. Actor ID, role, ownership, price, fee, commission, payment settlement and result winner are derived/validated server-side, never trusted from client.
- Lists use `?page=1&pageSize=20&sort=...`; `pageSize` is bounded at 100. Stable sort includes ID tie-break. Filters are allow-listed and combined with AND unless a route says otherwise.
- New resources return `201 Created` and `Location`; accepted async external work returns `202`; reads/actions with a result return `200`; idempotent no-content delete/revoke may return `204`.
- Write operations accept `Idempotency-Key` where retry can duplicate a booking/payment/refund or provider operation. Mutable entities include `rowVersion`/ETag for optimistic concurrency.
- Error shape is RFC 9457 Problem Details with `code`, field validation errors and `traceId`. Never echo SQL, exception internals, credential, token or provider secrets.

## 2. Error catalog

| HTTP | Codes/examples | Meaning |
|---|---|---|
| 400 | `validation_failed`, `invalid_score`, `invalid_request` | DTO or value violates validation |
| 401 | `invalid_credentials`, `token_expired`, `session_invalid` | Missing/invalid auth or refresh session |
| 403 | `forbidden`, `resource_not_owned`, `account_suspended` | Authenticated actor lacks permission/current active state |
| 404 | `resource_not_found` | Missing or intentionally hidden record |
| 409 | `duplicate_email`, `application_pending`, `invalid_transition`, `capacity_reached`, `duplicate_registration`, `concurrency_conflict`, `idempotency_conflict`, `resource_schedule_conflict` | Current database/business state conflicts |
| 422 | `payment_declined`, `refund_not_allowed`, `provider_rejected` | Syntactically valid business operation not accepted |
| 429 | `rate_limited` | Per-route/account/IP limit exceeded |
| 503 | `dependency_unavailable` | Database/provider temporarily unavailable; safe retry guidance only |

## 3. Auth, users and profile

| Method + endpoint | Actor | Request → response | Key errors |
|---|---|---|---|
| `POST /auth/register` | Public | `{name,email,password,phone?,area?,skillLevel?}` → Student DTO (+ token pair only if approved) | `duplicate_email`, validation, rate limit. No role/status/admin fields accepted. |
| `POST /auth/login` | Public | `{email,password}` → user summary, access JWT and refresh cookie | Generic `invalid_credentials`; `account_suspended`; rate limit |
| `POST /auth/refresh` | Refresh cookie + CSRF | CSRF header → rotated access JWT and refresh cookie | `session_invalid`; reuse revokes family |
| `POST /auth/logout` | Authenticated | CSRF header → 204, clear cookie | Idempotent |
| `POST /auth/logout-all` | Authenticated | `{rowVersion?}` → `{revokedCount}` | Current-user only; increments security version |
| `GET /auth/me` | Authenticated | — → `{id,name,email,role,accountStatus}` | 401 |
| `GET /users/me` | Authenticated | — → safe own profile projection | 401 |
| `PATCH /users/me/student-profile` | Student | `{displayName,phone?,area?,skillLevel,rowVersion}` → Student profile | wrong role, validation, stale version |
| `GET /users/{id}` | Admin | — → account summary without secrets | not found, forbidden |
| `GET /admin/users` | Admin | `?role&status&q&page&pageSize` → paged account summaries | enum/paging validation |
| `POST /admin/users/{id}/suspend` | Admin | `{reason,rowVersion}` → updated account/session count | 409 stale/last-Admin policy |
| `POST /admin/users/{id}/activate` | Admin | `{reason,rowVersion}` → updated account | 409 stale; does not revive old sessions |

Email verification/reset routes are omitted until product policy and email delivery are approved. A frontend token response must not put refresh tokens in JSON if using HttpOnly cookie transport.

## 4. Coach applications, Admin and Coach

| Method + endpoint | Actor | Request → response | Key errors |
|---|---|---|---|
| `POST /coach-applications` | Student | `{bio,area}` → application summary | `application_pending`, invalid role |
| `GET /coach-applications/me` | Student | `?page&pageSize` → own application history | 401/403 |
| `GET /admin/coach-applications` | Admin | `?status=PENDING&page&pageSize` → review queue | Admin policy |
| `POST /admin/coach-applications/{id}/approve` | Admin | `{rowVersion}` → approved application + Coach summary | not pending, applicant no longer Student, stale version |
| `POST /admin/coach-applications/{id}/reject` | Admin | `{reason,rowVersion}` → rejected application | reason required, not pending, stale version |
| `POST /admin/users/{id}/grant-organizer` | Admin | `{reason,contactEmail?,contactPhone?,rowVersion}` → Organizer profile summary | invalid role/state, already Organizer, stale version |
| `GET /coaches/{id}` | Public/Student | — → public coach profile/rating | 404 if unpublished or missing |
| `GET /coaches/me` | Coach | — → own profile | wrong role |
| `PATCH /coaches/me` | Coach | `{displayName,bio,area,specialties?,rowVersion}` → profile | validation/role |

Approval is one database transaction: lock app/user, check PENDING+STUDENT, promote role, create CoachProfile, store reviewer/time, revoke sessions, bump security version, audit/outbox. Rejection requires reason and does not create profile. Neither endpoint trusts user ID from body.

## 5. Courses, sessions and enrollment

| Method + endpoint | Actor | Request → response | Key errors |
|---|---|---|---|
| `GET /courses` | Public/Student | `?q&level&area&type&from&to&maxPrice&sort&page&pageSize` → published cards | validation/bounds |
| `GET /courses/{id}` | Public/Student | — → detail, fixed sessions, coach, capacity summary | 404 nonpublished/missing |
| `POST /coaches/me/courses` | Coach | course content + `Idempotency-Key` → draft course | wrong role/validation |
| `PATCH /coaches/me/courses/{id}` | owner Coach | allowed content/schedule fields + rowVersion → course | `resource_not_owned`, immutable-after-enrollment constraints |
| `POST /coaches/me/courses/{id}/publish` | owner Coach | `{rowVersion}` → published course | invalid transition/content/session count |
| `POST /admin/courses/{id}/archive` | Admin | `{reason,rowVersion}` → course status | audit/concurrency |
| `POST /courses/{id}/enrollments` | Student | `{paymentMethod?}` + idempotency key → enrollment + payment intent/order DTO | full/closed/duplicate, eligibility |
| `GET /enrollments/me` | Student | `?status&page&pageSize` → own enrollment summaries | — |
| `GET /courses/{id}/enrollments` | owning Coach/Admin | `?status&page&pageSize` → student roster projection | ownership |
| `POST /enrollments/{id}/cancel` | Student / policy-authorized Admin | `{reason?,rowVersion}` → cancellation/refund decision | cutoff, already completed, refund not allowed |
| `POST /enrollments/{id}/reviews` | completed Student | `{rating,reviewText?}` → review | not completed, duplicate, range |

Enrollment transaction locks the course, validates max capacity, writes price/payment-fee/commission/policy snapshots and inserts enrollment/payment intent. Provider authorization happens after commit. No browser action can mark settlement success.

## 6. Tournament, doubles, scoring and match

| Method + endpoint | Actor | Request → response | Key errors |
|---|---|---|---|
| `GET /tournaments` | Public/Student | `?format&level&area&from&to&status&page&pageSize` → public summaries | bounded filters |
| `GET /tournaments/{id}` | Public/Student | — → details/categories/availability | hidden/missing |
| `POST /organizer/tournaments` | Organizer | name/venue/timezone/dates/categories → draft | date/capacity validation |
| `PATCH /organizer/tournaments/{id}` | owning Organizer | allowed fields + rowVersion → tournament | ownership/state conflict |
| `POST /tournaments/{id}/registrations` | Student | `{categoryId,memberUserIds:[uuid,...]}` + idempotency key → registration + payment intent | one account for singles/two for doubles, duplicates, deadline/capacity/eligibility |
| `GET /registrations/me` | Student | `?status&page&pageSize` → own entries | — |
| `GET /organizer/tournaments/{id}/registrations` | owner Organizer | status/search/page → entry+members | ownership |
| `POST /organizer/registrations/{id}/approve` | owner Organizer | `{rowVersion}` → status | pending only, capacity/state |
| `POST /organizer/registrations/{id}/reject` | owner Organizer | `{reason,rowVersion}` → status/refund eligibility | pending only, policy snapshot |
| `POST /organizer/tournaments/{id}/brackets` | owner Organizer | `{categoryId,mode,rowVersion}` → bracket/version | insufficient approved entries, missing resources, already generated |
| `GET /tournaments/{id}/matches` | Public/participants/Organizer per visibility policy | `?categoryId&round&status&page&pageSize` → match summaries | visibility |
| `PATCH /organizer/matches/{id}/schedule` | owner Organizer | `{courtId,refereeId,startsAt,endsAt,rowVersion}` → scheduled match | court/referee overlap, invalid duration |
| `POST /organizer/matches/{id}/result` | authorized Organizer/referee policy | `{sets:[{setNo,scoreA,scoreB}],rowVersion}` → submitted result | invalid scoring rule/participant/stale state |
| `POST /organizer/matches/{id}/confirm-result` | authorized official distinct from submitter if dual-control enabled | `{rowVersion}` → confirmed result | rule mismatch, not submitted, conflict |
| `POST /organizer/matches/{id}/publish-result` | owning Organizer | `{rowVersion}` → published result + progression | not confirmed, invalid winner, conflict |
| `GET /tournaments/{id}/standings` | Public/participant/Organizer per policy | — → derived standings | visibility |

Doubles requires exactly two registered CoachMate user accounts. Client sends IDs, not partner display name; server checks user active/eligibility, no duplicate member, category format and registration uniqueness in one transaction.

## 7. Payments, refund and finance

These routes are provider-neutral future contracts; no real gateway is selected or implemented in this design phase.

| Method + endpoint | Actor | Request → response | Key errors |
|---|---|---|---|
| `GET /payments/me` | payer | `?status&from&to&page&pageSize` → own payment records | own scope |
| `GET /payments/{id}` | payer/Admin/authorized Organizer | — → payment safe summary | 404/403 |
| `POST /payments/{id}/cancel` | payer/authorized system | `{rowVersion}` → cancelled/pending state | state conflict |
| `POST /webhooks/payments/{provider}` | verified provider | provider-signed raw event → 2xx | signature/replay/amount/idempotency validation |
| `GET /admin/refunds` | Admin | filters/page → refund queue | Admin policy |
| `POST /admin/payments/{id}/refunds` | Admin/authorized owner under policy | `{amountVnd,reason,Idempotency-Key}` → refund request | policy/remaining amount/state |
| `GET /admin/finance/summary` | Admin | `?from&to&timeZone` → aggregate summary | reporting bounds |
| `GET /finance/me/payouts` | Coach/Organizer | period/status/page → own payouts | own payee |
| `POST /admin/payouts` | Admin/finance permission | `{payeeIds,periodStart,periodEnd,Idempotency-Key}` → payout batch summary | invalid period/duplicate/ineligible |
| `POST /admin/payouts/{id}/approve` | Admin with required separation policy | `{rowVersion}` → approved payout | dual-control/state |

## 8. Notifications and AI Assistant

| Method + endpoint | Actor | Request → response | Key errors |
|---|---|---|---|
| `GET /notifications/me` | Authenticated | `?unreadOnly&page&pageSize` → own inbox | — |
| `PATCH /notifications/{id}/read` | recipient | `{read:true}` → notification | not owner |
| `POST /notifications/me/read-all` | recipient | — → `{updatedCount}` | — |
| `POST /ai/assistant/queries` | Authenticated role-aware user | `{question,pageContext?}` → `{intent,text,actions[],chips[]}` | length/rate limit/unsupported intent |
| `GET /students/me/course-recommendations` | Student | `?limit=1..3` → score/reason/course | own profile only |
| `GET /coaches/me/course-forecasts` | Coach | `?courseId?` → forecast/explanation/version | own courses only |
| `GET /tournaments/{id}/matches/{matchId}/prediction` | authorized read policy | — → Elo probabilities/confidence/reason/version | visibility/bye |

AI results are advisory. Assistant derives actor role from token, scopes every query, and may only return allow-listed CoachMate routes. Do not persist raw prompts by default. No assistant endpoint can invoke approval, payment, refund, score or result mutation.

## 9. API specification discrepancy record

This catalog recommends exact Sprint 1 prompt paths for identity/Admin. `API_SPECIFICATION.md` currently proposes `/coaches/me/applications`, `/admin/users/{id}/status` and `/admin/users/{id}/organizer-role`. This document recommends `/coach-applications`, separate `POST .../suspend` and `.../activate`, and `POST .../grant-organizer` to match the explicit Sprint 1 endpoint list. Treat the routes as **proposed canonical**, not implemented. Before code, accept this route catalog and update the older proposed specification in the same design-review change; do not publish both route shapes.
