# Frontend Audit

## Scope and evidence

Audit date: 2026-11-17. The repository contains a Vite React 19 + TypeScript application under `frontend/`, with source in `frontend/src/`. The app is a browser demo. It has no API client, API base URL, backend solution, database client, or sign-in flow. The original prototype is `frontend/CoachMate MVP.html` and remains a separate reference.

Primary evidence: `frontend/package.json`, `frontend/vite.config.ts`, `frontend/src/main.tsx`, `frontend/src/App.tsx`, `frontend/src/domain/types.ts`, `frontend/src/data/repository.ts`, `frontend/src/data/seed.ts`, and all source/test files under `frontend/src/`.

## Architecture found

- `src/App.tsx` declares routes and mounts `DemoRoleProvider` and `AppShell`.
- `src/{student,coach,organizer,admin}` contain role-specific page flows. Several routes render page components from one large journey file per area.
- `src/domain/` contains deterministic business rules for course search/capacity, student actions, coach actions, tournament operations, finance, admin operations, and all five AI features.
- `src/data/` contains the seed fixture, repository adapter, course favorites, and view preferences.
- `src/design-system/` and `src/styles/` contain shared components/tokens and CSS.
- Vitest uses the Node environment and includes `src/**/*.test.ts`. There is no browser/E2E test setup in the package scripts.

## Runtime and persistence

The main state is a version-2 `DemoState` stored under `coachmate-demo-state-v2`. `createDemoRepository()` validates the broad state shape, clones returned state, falls back to seed state, and migrates a legacy `coachmate-cp3-mvp-v1` record. The role switcher has separate `coachmate-demo-role-v1` browser storage. Course favorites use `coachmate-course-preferences-v1`. Search/filter view preferences use `sessionStorage` with version 1. See `src/data/repository.ts`, `src/data/coursePreferences.ts`, `src/data/useCourseFavorites.ts`, `src/data/useViewPreference.ts`, and `src/layout/DemoRoleProvider.tsx`.

Mutations are generally pure state transitions in `domain/*Flows.ts`, followed by a whole-state repository save from the page. This is appropriate for a single-user demo. It is not a server persistence, identity, concurrency, or security boundary. Saving the whole state can lose concurrent changes if translated directly into multi-user API writes.

## Authentication and authorization

There is no registration, password, sign-in, JWT, refresh token, server session, or enforceable permission check. `DemoRoleProvider` selects a role for demonstration. Admin account role/status changes are data in `accountOverrides` and do not restrict navigation or calls. Route access must be enforced server-side in a production backend.

## Implemented experience and classification

Classification is per user-visible flow, not a claim of production readiness.

| Area | Observed behavior | Classification |
|---|---|---|
| Route navigation and role switch | React Router routes and local selected role | IMPLEMENTED, LOCAL_ONLY |
| Student marketplace | Search, filters, sorting, detail, saved courses | IMPLEMENTED, LOCAL_ONLY |
| Course checkout | Validation, enrollment and simulated payment records | MOCKED, LOCAL_ONLY |
| Tournament registration | Singles/doubles inputs, simulated payment, pending review | MOCKED, LOCAL_ONLY |
| Coach course create/edit | Local course state transitions and profile updates | IMPLEMENTED, LOCAL_ONLY |
| Coach Pro | Local subscription and simulated payment records | MOCKED, LOCAL_ONLY |
| Organizer approvals and match outcomes | Local state transitions, bracket progression, simulated refund | IMPLEMENTED, LOCAL_ONLY |
| Admin account overrides/moderation | Local override and course status changes | IMPLEMENTED, LOCAL_ONLY |
| Reports and finance | Calculated from demo entities/settings | IMPLEMENTED, LOCAL_ONLY |
| AI recommendations, forecast, scheduling and Elo | Deterministic TypeScript algorithms over demo state | IMPLEMENTED, LOCAL_ONLY |
| AI assistant | Rule/regex intent matching and role/page-aware answer assembly | IMPLEMENTED, LOCAL_ONLY; bounded intents |
| Notifications | Small sample notification UI/read state in shell | MOCKED, LOCAL_ONLY; no delivery service |
| Attendance, student cancellation, dispute handling | No implemented workflow found | UI_ONLY or NOT PRESENT, see open decisions |

## Route inventory summary

The route tree declares 52 path routes, including 12 redirects, and 40 rendered destinations including the design showcase and 404. The role page count is 11 Student, 9 Coach, 10 Admin, and 8 Organizer (38 role pages). Full inventory and per-route source are in `ROUTE_INVENTORY.md`.

## Known source/document mismatches

- Current repository writes the main state to `coachmate-demo-state-v2`; older project guidance and AI notes refer to `coachmate-cp3-mvp-v1`. The latter is only a legacy migration input in current code.
- The source contains deterministic algorithms called AI but no LLM or external AI integration.
- Documentation predates the current Admin System pages, registration confirmation route, and some UI-polish additions. Current route and source behavior takes precedence.
- The frontend is based on demo records. Account records for built-in Admin/Organizer are assembled from fixture constants, and Coach records do not carry email in the `Coach` entity.

## Architecture implications

Retain existing rules as the migration baseline. Move persistence, authorization and payment state to server-owned application services. Treat UI labels, role selection, disabled controls, LocalStorage checks and toast messages as presentation behavior only. Add production policies only after recording decisions in `OPEN_BUSINESS_DECISIONS.md`.
