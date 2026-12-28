# CoachMate Backend — Authentication & Authorization

## 1. Account and role rules

There is one current role on `users.role`: `STUDENT`, `COACH`, `ORGANIZER` or `ADMIN`. Role authority is always server-derived. Public registration DTO must not include `role`, `accountStatus`, `isAdmin`, `isApproved` or permissions; server creates ACTIVE Student plus StudentProfile in one transaction. No public Admin/Organizer registration.

Student submits a Coach application. Admin approves or rejects. Approval atomically changes role to Coach, creates CoachProfile, records reviewer/time, revokes refresh sessions, increments `security_version` and writes audit. Rejection preserves Student role, stores reason/reviewer/time and does not create CoachProfile. Admin alone grants Organizer and creates OrganizerProfile in an atomic, audited transition.

## 2. Password and login

- Use `PasswordHasher<User>` from ASP.NET Core Identity (adaptive PBKDF2 implementation) and verify with its rehash-needed result; configure current secure work factor. Never store plaintext or reversible passwords.
- Normalize email with trim and invariant lowercase into `normalized_email`; unique database index is final authority. Preserve original presentation email separately.
- Login uses a generic failure response for unknown email, wrong password, suspended account or unverified account if verification is later required. Use consistent timing where practical and rate limits by IP plus normalized account hash.
- Return no password hash, security version or full sensitive profile fields.
- Public registration returns `201` and creates Student/Profile atomically. If auto-login is included, issue first token pair only after commit; explicit policy must define registration token behavior.

Email verification and password reset are not specified in sufficient detail. `email_verified_at` is reserved; Phase 1 architecture does not claim verified email or add token tables. Confirm delivery, expiry, resend, account activation and recovery rules before public launch.

## 3. JWT access token

Recommended baseline: short-lived access JWT (5–10 minutes), sent as `Authorization: Bearer`. Sign with an asymmetric P-256 key or a high-entropy, rotated signing key held outside source control. Pin issuer, audience, allowed algorithm and key ID (`kid`). Claims: `sub=user UUID`, one `role`, `security_version`, `jti`, `iat`, `nbf`, `exp`; avoid email/phone/PII.

The token includes the account security version at issue time. Authorization verifies current account status/version so role changes and suspension invalidate existing access tokens, not only refresh sessions. Use a low-latency cache with a documented short maximum staleness or a DB lookup for high-risk routes; if immediate global revocation is a hard requirement, do not rely on an unchecked JWT alone. Keep expiry short to limit residual exposure.

Validate token signature, `iss`, `aud`, `exp`, `nbf`, algorithm, `sub`, recognized role and `security_version`. Return 401 for invalid/expired credentials, 403 for an authenticated actor lacking policy/ownership. Never accept identity from query/body.

## 4. Refresh token rotation and lifecycle

### Token format and storage

- Generate 32 random bytes with `RandomNumberGenerator`; encode URL-safe. The raw token exists only at client/transport and in memory during issuance.
- Persist SHA-256 hash as `bytea`, token `family_id`, `user_id`, created/expiry, consumed/revoked timestamps, replacement session ID, and minimal device/IP/user-agent metadata subject to retention.
- Never log or return a token except in the intended response/cookie. Do not store raw token in LocalStorage, database, telemetry or exception messages.

### Rotation flow

```mermaid
sequenceDiagram
  participant B as Browser
  participant API as Auth API
  participant DB as PostgreSQL
  B->>API: POST /api/v1/auth/refresh (cookie + CSRF)
  API->>API: Hash opaque token
  API->>DB: Begin; lock matching session by token_hash
  DB-->>API: Current row / consumed or revoked row
  alt Current and unexpired, user active/version valid
    API->>API: Generate successor token + hash
    API->>DB: Consume old, insert successor in same family, link replacement
    API->>DB: Commit
    API-->>B: New access JWT; Set-Cookie successor refresh token
  else Previously consumed token reused
    API->>DB: Revoke all active family sessions; audit security event; commit
    API-->>B: 401 generic session invalid
  else Expired, revoked or suspended account
    API-->>B: 401; clear refresh cookie
  end
```

The row lock/conditional update permits only one concurrent refresh winner. A replay after successful rotation revokes the active family. A fresh login starts a new family. Refresh sessions are revoked on logout, logout-all, suspension, password reset, Coach/Organizer role transition and security incident. Old rows remain as evidence through retention period; cleanup only deletes expired sessions after audit/security retention rules.

### Logout

- `POST /auth/logout`: revoke current presented session idempotently; clear cookie.
- `POST /auth/logout-all`: revoke all active user sessions; bump `security_version`; clear current cookie.
- Session revocation is committed before success response. Duplicate logout is a safe no-op.

## 5. Browser cookie and CSRF model

For a browser SPA, prefer a short-lived access token held only in memory and a refresh token in a cookie with `HttpOnly; Secure; SameSite=Lax; Path=/api/v1/auth`. Require HTTPS; use the .NET dev certificate locally. Align frontend/API under same-site deployment when possible. Protect refresh/logout/logout-all and cookie-authenticated actions with exact Origin/Referer allow-list and anti-CSRF token/custom header. CORS is explicit, never wildcard with credentials.

If deployment is cross-site, cookie requires `SameSite=None; Secure` and a robust CSRF token mechanism; this is a deployment decision to confirm. `SameSite` is defense-in-depth, not the only CSRF control. Access JWT is sent explicitly as bearer. Do not put either token in localStorage.

## 6. RBAC and resource ownership

| Role | Allowed resource scope (examples) |
|---|---|
| Student | Own profile, applications, enrollments, tournament registrations, payment history, notification inbox, eligible course/tournament reads |
| Coach | Own profile and courses; enrollment roster for owned courses; own subscriptions/revenue; cannot query/change another Coach's records by changing ID |
| Organizer | Tournaments owned/assigned to actor, their entries/resources/matches/results/payouts; no Admin account management |
| Admin | User and Coach application review, account status/Organizer grant, course moderation, system policy/settings, audit and platform reports; actions are audited |

Every endpoint uses role policy plus ownership query/scoped authorization. For child resource operations, query through the authorized parent (`course.coach_user_id`, `tournament.organizer_user_id`) instead of loading arbitrary IDs and trusting the client. Organizer collaboration is not yet modeled; v1 assumes one owner per tournament until team access is approved.

Fallback policy requires authenticated access except explicitly public discovery/register/login/health/OpenAPI-dev routes. Public routes return only published/visible records.

## 7. Suspension and role change

Suspension transaction: lock user, set `SUSPENDED`, increment security version, revoke every active refresh session, append audit and outbox event. Login and refresh check status server-side. Reactivation requires Admin, reason, version match and audit; it does not restore old sessions.

Role change is limited to explicit transitions; no arbitrary `PATCH role`. Coach and Organizer transitions have dedicated application/grant use cases. Do not allow changing/removing last active Admin through ordinary user management; bootstrap and high-risk Admin changes use protected operator flow and an auditable confirmation. Exact multi-Admin recovery/dual control is open.

## 8. Authorization controls and abuse prevention

- Validate DTO shape/length/enums before handler; check state/ownership again inside transaction.
- Rate-limit register/login/refresh/password recovery/application submission and expensive assistant queries. Use generic login errors; avoid account enumeration.
- Enforce CSRF/CORS, TLS, security headers, request size limits and safe same-origin resource links.
- Use optimistic concurrency `row_version` for mutable admin/application/course/tournament/match resources.
- Audit role/status/review, policy, payment/refund, score publish, payout and setting transitions, never credential/token values.
- User role claim from JWT is not sufficient for sensitive operations if token version/status is stale; validate current security state.
- Admin APIs must not be reachable by Student, Coach or Organizer even if frontend hides controls.
