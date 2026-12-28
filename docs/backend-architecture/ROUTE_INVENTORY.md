# Route Inventory

Source of truth: `frontend/src/App.tsx` (route declarations at lines 40–104); role navigation is `frontend/src/navigation/roleNavigation.tsx`. Route declarations by group are Student `App.tsx:46–56`, Coach `:60–68`, Admin `:72–83`, Organizer `:87–94`. The AppShell provides layout, role switching, global search/notifications and assistant. These routes do not have server-side access control in the current demo.

Status key: **LOCAL_ONLY** = state belongs to this browser; **MOCKED** = simulated records/transactions; **IMPLEMENTED** = usable demo interaction; **UI_ONLY** = view without a real workflow. Data needs are proposed from the page's current dependencies.

## Student / player (11 rendered routes)

| Route | Page and purpose | Main UI/actions | Data shown or needed | Current implementation |
|---|---|---|---|---|
| `/courses` | Course marketplace | Search, combine filters, sort, save favorite, open detail | Course, coach, enrollment capacity, rating, favorite IDs | IMPLEMENTED, LOCAL_ONLY |
| `/courses/:courseId` | Course detail | View course/coach/schedule/capacity, go to checkout | Published course, coach, enrollments | IMPLEMENTED, LOCAL_ONLY |
| `/courses/:courseId/checkout` | Review and request enrollment | Enter student/contact/payment-demo data, confirm | Course, current student, capacity, payment method | MOCKED, LOCAL_ONLY |
| `/tournaments` | Tournament marketplace | Browse and filter tournaments | Tournament and registration counts | IMPLEMENTED, LOCAL_ONLY |
| `/tournaments/:tournamentId` | Tournament detail | View information/bracket; open registration | Tournament, participants, matches | IMPLEMENTED, LOCAL_ONLY |
| `/tournaments/:tournamentId/register` | Tournament registration | Singles/doubles form, partner and skill/club inputs, confirm | Tournament, current student, fee, payment method | MOCKED, LOCAL_ONLY; review starts pending |
| `/me/courses` | Student courses | List enrolled courses and open details | Enrollment, course, coach, schedule | IMPLEMENTED, LOCAL_ONLY |
| `/me/tournaments` | Student tournaments | List own registrations/status and details | TournamentRegistration, tournament, payment | IMPLEMENTED, LOCAL_ONLY |
| `/me/payments` | Student payment history | Read-only simulated ledger | Payment, enrollment/registration references | MOCKED, LOCAL_ONLY |
| `/me/profile` | Student profile | Edit name, phone, email, area, level | Student profile and derived counts | IMPLEMENTED, LOCAL_ONLY |
| `/me/confirmation/:kind/:recordId` | Registration confirmation | Show related record/payment and links to activities | Enrollment/registration and payment | MOCKED, LOCAL_ONLY |

## Coach (9 rendered routes)

| Route | Page and purpose | Main UI/actions | Data shown or needed | Current implementation |
|---|---|---|---|---|
| `/coach/dashboard` | Coach overview | KPIs, recent registrations, forecast, quick actions | Coach-owned courses/enrollments/subscriptions | IMPLEMENTED, LOCAL_ONLY; selected demo coach |
| `/coach/courses` | Course list/performance | Browse, open public detail, edit, create | Coach-owned course and enrolment-derived finances | IMPLEMENTED, LOCAL_ONLY |
| `/coach/courses/new` | Create course | Submit course fields | Coach, course fields, settings | IMPLEMENTED, LOCAL_ONLY; creation publishes immediately |
| `/coach/courses/:courseId/edit` | Edit course content | Edit title/type/level/goal/curriculum/requirements/image | Owned course | IMPLEMENTED, LOCAL_ONLY; price/schedule/capacity are locked |
| `/coach/students` | Enrolled students | Browse course enrolments and student details | Enrollment, student, course | IMPLEMENTED, LOCAL_ONLY |
| `/coach/schedule` | Teaching schedule | View course dates, days and times | Coach courses | IMPLEMENTED, LOCAL_ONLY |
| `/coach/revenue` | Revenue and commission | View GMV, commission, payout details | Enrollment snapshots, course, settings | IMPLEMENTED, LOCAL_ONLY |
| `/coach/pro` | Coach Pro | Subscribe/cancel | Coach, settings, subscriptions, simulated payment | MOCKED, LOCAL_ONLY |
| `/coach/profile` | Coach public profile | Edit profile and specialties | Coach | IMPLEMENTED, LOCAL_ONLY |

## Admin (10 rendered routes plus 2 legacy aliases)

| Route | Page and purpose | Main UI/actions | Data shown or needed | Current implementation |
|---|---|---|---|---|
| `/admin/dashboard` | System overview | KPI, recent activity, shortcuts | Accounts, courses, payments, activity | IMPLEMENTED, LOCAL_ONLY |
| `/admin/accounts` | Account directory | Search/filter role/status, update demo role/status | Demo accounts, coaches, students, overrides | IMPLEMENTED, LOCAL_ONLY; not authentication |
| `/admin/coaches` | Coach directory | Filter/view coach accounts | Coach profiles | IMPLEMENTED, LOCAL_ONLY |
| `/admin/students` | Student directory | Filter/view student accounts | Student profiles | IMPLEMENTED, LOCAL_ONLY |
| `/admin/courses` | Course moderation | Filter and set published/draft/archived | Course, coach, enrolment history | IMPLEMENTED, LOCAL_ONLY |
| `/admin/transactions` | Platform ledger | Read payment status/method/amount | Payment and references | MOCKED, LOCAL_ONLY |
| `/admin/reports` | Finance/funnel report | Read calculated financial and funnel metrics | Payments, enrollments, registrations, cost plans, settings | IMPLEMENTED, LOCAL_ONLY |
| `/admin/settings` | Assumptions/settings | Edit fee/commission/Coach Pro assumptions and validation status | BusinessSettings, assumptionStatuses | IMPLEMENTED, LOCAL_ONLY |
| `/admin/activity` | Activity log | Browse recent local actions | ActivityLogEntry | LOCAL_ONLY; bounded local log |
| `/admin/profile` | Admin profile surface | Shared account/profile presentation | Built-in demo account | PARTIAL; not a credential profile |
| `/admin/finance` | Legacy alias | Redirect to `/admin/reports` | None | Redirect |
| `/admin/assumptions` | Legacy alias | Redirect to `/admin/settings` | None | Redirect |

The route `/admin` redirects to `/admin/dashboard`. Six legacy Organizer aliases redirect from `/admin/tournaments`, `/admin/tournaments/new`, `/admin/tournaments/:tournamentId`, `/admin/schedule`, `/admin/results`, and `/admin/operations` to their Organizer equivalents. They are included in the 12 redirects counted in the source tree.

## Organizer (8 rendered routes)

| Route | Page and purpose | Main UI/actions | Data shown or needed | Current implementation |
|---|---|---|---|---|
| `/organizer/dashboard` | Tournament operations overview | Summary and quick links | Tournament, registrations, matches, activity | IMPLEMENTED, LOCAL_ONLY |
| `/organizer/tournaments` | Tournament directory | Browse/open/create tournaments | Tournament, counts, economics | IMPLEMENTED, LOCAL_ONLY |
| `/organizer/tournaments/new` | Create/configure tournament | Define format, dates, fees, caps, costs | Tournament, cost plan | IMPLEMENTED, LOCAL_ONLY |
| `/organizer/tournaments/:tournamentId` | Manage one tournament | Approve/reject entries, generate bracket, enter score | Tournament, registrations, court, referee, matches | IMPLEMENTED, LOCAL_ONLY; generated payment/refund simulated |
| `/organizer/operations` | Court/referee management | Add/edit/delete resources | Court, Referee, scheduled matches | IMPLEMENTED, LOCAL_ONLY |
| `/organizer/schedule` | Tournament schedule | Browse match time/court/referee | Match, tournament, participant, resources | IMPLEMENTED, LOCAL_ONLY |
| `/organizer/results` | Match results and standings | Read bracket/results/rankings | Match, registrations, tournament | IMPLEMENTED, LOCAL_ONLY |
| `/organizer/profile` | Organizer profile surface | Shared account/profile presentation | Built-in demo account | PARTIAL; no full organizer profile entity |

`/organizer` redirects to `/organizer/dashboard`.

## Utility routes and fallback

| Route | Purpose | Status |
|---|---|---|
| `/` | Redirect to `/courses` | Redirect |
| `/design-system` | Shared UI showcase | IMPLEMENTED; no business data |
| `*` | Not found page | IMPLEMENTED |

## Data/backend mapping rules

Every listed state-changing page needs server-side ownership and validation. Do not expose the current selected role as proof of authorization. Use paginated/search endpoints for directories, courses, tournaments, registrations, payments and activity. Payment history and confirmation must read durable payment/order records. Filters/sorts may initially remain query parameters. Favorites are per authenticated student if retained as a product feature; current browser-only preference is not a backend contract.
