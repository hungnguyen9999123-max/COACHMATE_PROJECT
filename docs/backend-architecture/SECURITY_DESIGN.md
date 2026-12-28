# Security Design

> **Phase 0 security audit.** The detailed Phase 1 auth/session/RBAC target is [04_AUTHENTICATION_AUTHORIZATION.md](04_AUTHENTICATION_AUTHORIZATION.md). Product/deployment decisions still open there must be settled before their features ship.

The frontend has no authentication or security boundary. This document proposes backend controls required before real users, personal information, or money are handled.

## Identity and credentials

- Hash passwords with a modern adaptive password hashing implementation supported by the chosen .NET identity library, with per-user salt and reviewed work factor. Never log or persist raw passwords.
- Use email verification and secure recovery flows only after account policy is approved. Apply generic login/recovery responses to reduce account enumeration.
- Issue short-lived JWT access tokens with pinned issuer/audience/algorithm, signing-key rotation, `sub`, role IDs, issued/expiry times and unique token ID. Avoid unnecessary PII in claims.
- Use high-entropy opaque refresh tokens; store only a cryptographic hash. Rotate on every use, revoke old token, detect reuse and revoke the token family. Set cookies Secure, HttpOnly, SameSite where browser architecture permits; protect refresh/logout from CSRF.
- Do not store bearer tokens in LocalStorage. Prefer HttpOnly secure cookie refresh and short-lived in-memory access tokens, subject to the selected SPA/API deployment topology.

## Authorization

- Use role policies plus resource-based authorization in Application services. Roles alone are insufficient.
- Student may view/change own permitted profile and read own enrollments, registrations, notifications, payments and recommendations.
- Coach may mutate owned profile/courses and read enrollments for owned courses; cannot change another coach's records by altering IDs.
- Organizer may manage only assigned tournaments, registrations, matches and resources. The current demo has no organizer-to-tournament ownership model; add one before API exposure.
- Every account has exactly one current role in `users.role`. Public registration always assigns Student; clients cannot assign or elevate roles. Coach promotion requires Admin approval of a pending application. Organizer is granted only by Admin.
- Coach approval is a single transaction: lock pending application and Student account, persist reviewer/time, promote role, create CoachProfile, revoke refresh sessions and append audit. Rejection requires a reason, preserves Student role/history and creates no CoachProfile. Organizer grant similarly creates profile, changes role, revokes sessions and audits atomically.
- Bootstrap the initial Admin only through a one-time protected operational command. Never ship default credentials or an unauthenticated bootstrap endpoint.
- Admin endpoints require explicit admin policy and audit. Account suspension must be checked against current server state.
- Check ownership on every nested resource, including payment references, upload keys and AI context. Return consistent 404/403 behavior to avoid resource enumeration.
- Never trust `role`, `actorName`, `studentId`, `coachId`, `isCurrentStudent`, status, price, commission, winner or payment state from client DTOs when server can derive them.

## Input and browser security

- FluentValidation and domain checks for all writes; length limits and allow-listed enums. Parameterize queries. Restrict pagination and search size.
- Use restrictive CORS allow-list by deployed environment; do not use wildcard credentialed CORS.
- Add ASP.NET rate limiting by IP and user for login, refresh, assistant, search, registration and webhooks. Use separate limits and response headers.
- Deploy TLS only; HSTS, secure headers, content-security policy appropriate to Vite asset delivery, `X-Content-Type-Options`, frame controls and Referrer-Policy.
- Encode user text; sanitize rendered rich content if rich text is later introduced. Prevent open redirects by allow-listing assistant action URLs.
- Prevent mass assignment through explicit request DTOs. Validate ownership and concurrency after model validation.

## Payments and financial safety

- No payment gateway exists in the frontend. For production, select a provider and define order states before implementation.
- Never store raw card/bank credentials. Use provider-hosted/tokenized payment methods.
- Verify webhook signatures against raw request bytes, timestamp/replay windows and provider reference/amount/currency. Store idempotency/provider event IDs with unique constraints. Reconcile asynchronous events.
- Client redirect is not proof of payment. Only verified provider callbacks/server-to-server retrieval can settle a payment.
- Model refund as its own stateful record. Don't directly rewrite successful payment into refunded without audit/provider confirmation.
- Lock course capacity and tournament registration slots atomically with order initiation to avoid overbooking. Decide how seats release on failed/expired payment.

## Files and personal data

- Cloudflare R2 private bucket. Use short-lived signed upload/download URLs, generated keys, file size/extension and content-signature validation, malware scanning as deployment policy requires, and ownership checks.
- Collect only required contact/profile fields. Define purpose, retention, export, correction and deletion/anonymization rules. Restrict referee/student contact visibility by role.
- Do not include passwords, tokens, payment secrets, full phone/email, assistant prompts or unnecessary profile fields in application logs.
- Do not promise client-side LocalStorage privacy in production. Browser storage is editable/readable by scripts running in that origin and visible to the local profile user.

## Audit, errors and resilience

- Append audit events for role/status changes, moderation, enrollment/payment/refund state, bracket generation, match score changes and configuration changes. Capture server actor, UTC time, correlation and resource ID. Audit log is append-only and separately access-controlled.
- Serilog structured logs redact sensitive values and carry trace/correlation IDs. Return ProblemDetails with stable error code; never return stack traces, SQL, JWTs or secrets.
- Health checks expose liveness and readiness. Back up PostgreSQL, encrypt backups, test restore and set RPO/RTO with project owners.
- Use optimistic concurrency for mutable courses/settings/matches and explicit DB transactions for cross-entity transitions.
- Secrets use deployment secret storage, never source control or docs. Rotate database, signing, R2 and provider credentials.

## AI-specific controls

- Preserve user/resource authorization before loading any data for recommendations, forecast, finance answers, schedule or Elo prediction.
- Do not accept role from assistant request. Derive from claims. Coach financial query must use the authenticated coach rather than current `DEFAULT_COACH_ID` behavior.
- Validate question length and throttle automated queries. Restrict assistant output links to known same-origin application routes.
- Do not persist raw prompts unless retention and user notice have been approved. Current deterministic features need no LLM or external AI service.
- Label predictions as estimates; expose the existing explanation/confidence and track algorithm version if output is persisted.

## Deployment and operations

Run API and PostgreSQL in Docker Compose for local development with non-production credentials. Production secrets, TLS termination, database network isolation, migration execution, backup, monitoring and alerting remain deployment decisions. Configure explicit environments and never use demo data as real personal data.
