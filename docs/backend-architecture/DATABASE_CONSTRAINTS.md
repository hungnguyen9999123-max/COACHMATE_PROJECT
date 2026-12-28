# CoachMate database constraints and integrity rules

> This document started as the seven-table Identity constraint proposal. The full target constraints for all modules are consolidated in [02_DATABASE_DESIGN.md](02_DATABASE_DESIGN.md); use the DBML [03_DATABASE_ERD.dbml](03_DATABASE_ERD.dbml) for table/FK structure. The named identity rules below remain applicable.

This document supplements `DATABASE_DESIGN.md`. Named constraints are part of the initial schema contract so application errors can map predictably to user-facing responses. PostgreSQL remains the final authority for concurrency-sensitive uniqueness and referential integrity.

## Identity and session constraints (Sprint 1)

| Table | Constraint / index | Rule |
|---|---|---|
| `users` | `users_pkey` | UUID primary key. |
| `users` | `users_normalized_email_uq` | Unique trimmed, lowercase email. Normalize in the application and enforce uniqueness in PostgreSQL. |
| `users` | `users_role_ck` | Role is one of `STUDENT`, `COACH`, `ORGANIZER`, `ADMIN`. Exactly one current role. |
| `users` | `users_account_status_ck` | Status is `ACTIVE` or `SUSPENDED`. |
| `users` | `users_display_name_ck` | Trimmed display name is non-empty. |
| `users` | `users_row_version_ck` | `row_version >= 1`. |
| `refresh_sessions` | `refresh_sessions_token_hash_uq` | Each opaque token hash is unique; plaintext refresh tokens are never stored. |
| `refresh_sessions` | `refresh_sessions_expiry_ck` | `expires_at > created_at`. |
| `refresh_sessions` | `refresh_sessions_replacement_fk` | Replacement is a session in the same rotation chain; validate matching `family_id` in the service/transaction. |
| `refresh_sessions` | `refresh_sessions_user_fk` | User deletion is restricted while session history exists. |
| `student_profiles` | `student_profiles_user_fk` | `user_id` is both PK and FK to `users`; profile is retained after role promotion. |
| `coach_profiles` | `coach_profiles_user_fk` | `user_id` is both PK and FK; created only by successful coach approval. |
| `organizer_profiles` | `organizer_profiles_user_fk` | `user_id` is both PK and FK; created only by Admin role grant. |
| `coach_applications` | `coach_applications_user_fk` | Applicant and reviewer reference users with delete restricted. |
| `coach_applications` | `coach_applications_one_pending_per_user_uq` | Partial unique index on `user_id WHERE status = 'PENDING'`. |
| `coach_applications` | `coach_applications_status_ck` | Status is `PENDING`, `APPROVED` or `REJECTED`. |
| `coach_applications` | `coach_applications_review_state_ck` | Pending has no reviewer, review time or rejection reason. Approved/rejected has reviewer and time. Rejected requires a non-empty trimmed reason; approved has no reason. |
| `audit_logs` | `audit_logs_metadata_object_ck` | `metadata` is a JSON object and contains only allow-listed non-secret data. |

PostgreSQL checks cannot safely assert that a profile's existence matches another table's current role. Enforce these cross-table lifecycle rules in a single application transaction, backed by integration tests: Student registration creates a Student profile; Coach approval changes role and creates Coach profile; Organizer grant creates Organizer profile. There must never be an unapproved Coach profile.

Representative SQL (EF migrations should create equivalent named constraints):

```sql
CREATE UNIQUE INDEX coach_applications_one_pending_per_user_uq
    ON coach_applications (user_id)
    WHERE status = 'PENDING';

ALTER TABLE coach_applications
  ADD CONSTRAINT coach_applications_review_state_ck CHECK (
    (status = 'PENDING' AND reviewed_by_user_id IS NULL AND reviewed_at IS NULL
      AND rejection_reason IS NULL)
    OR (status = 'APPROVED' AND reviewed_by_user_id IS NOT NULL AND reviewed_at IS NOT NULL
      AND rejection_reason IS NULL)
    OR (status = 'REJECTED' AND reviewed_by_user_id IS NOT NULL AND reviewed_at IS NOT NULL
      AND length(trim(rejection_reason)) > 0)
  );
```

## Application and transaction invariants

### Public registration

The registration DTO has no role field. The service assigns `STUDENT`; user and `student_profiles` are inserted in one transaction. A duplicate normalized email returns a conflict without leaking whether the email belongs to a particular role. Concurrent duplicate registration is resolved by `users_normalized_email_uq`, not a pre-check alone.

### Coach application and review

- Only an authenticated Student may submit. Reject if a pending application exists or a Coach profile/current Coach role already exists.
- Admin review loads and locks the application and applicant rows (`SELECT ... FOR UPDATE`) and requires current state `PENDING` plus applicant role `STUDENT`.
- Approval, in one transaction: mark application `APPROVED` with reviewer/time; update user role to `COACH` and increment row version; create Coach profile from the reviewed application data; revoke every active refresh session for that user with a reason; insert audit entry. Any failure rolls back all writes.
- Rejection, in one transaction: require and trim a reason; set `REJECTED`, reviewer and time; leave user as Student and do not create Coach profile; insert audit entry. Historical applications remain queryable.
- Conditional update/row version and constraints protect against simultaneous Admin reviews. A second reviewer receives a conflict and cannot overwrite the first decision.

### Organizer grant and account suspension

Only Admin may grant Organizer. Lock the target user, validate allowed source role and status, then update role/create profile/revoke sessions/audit in one transaction. Suspension and reactivation are audited and invalidate active sessions. Admin grant and review endpoints must never accept the caller's claimed role as authority.

### Refresh rotation

Store only a cryptographic hash of a high-entropy opaque token. Rotate atomically: consume current session, insert replacement in the same family and link it. If a consumed token is replayed, revoke active family sessions and record the security event. Concurrent refresh requests must result in at most one successful rotation.

## Future domain constraints

- All VND values use integer `BIGINT`, with nonnegative checks where applicable. Reject overflow and invalid currency/amount combinations.
- Course capacity requires `minimum_students > 0`, `maximum_students >= minimum_students`, nonnegative price, positive session count and duration. Capacity reservations must lock/update atomically.
- Enrollment uniqueness/status rules use a partial unique index only after the cancellation/re-enrollment policy is fixed. Preserve cancelled history.
- Payment provider references and idempotency keys are unique within their defined scope. Never mutate an established amount; represent refunds as linked records.
- Tournament category and registration FKs must belong to the same tournament; a plain FK is insufficient, so include tournament ID in composite keys/FKs or validate transactionally.
- Match scores, participant count and winner membership are validated by domain service and transaction. Bye matches permit absent participants and have explicit state.
- Financial and audit records are append-only at the application permission layer. Do not cascade-delete business history.

## Error mapping

Map unique/check/FK violations to stable domain errors (duplicate email/application, invalid state, conflict) without returning SQL text or constraint internals. Log the named constraint and correlation ID server-side. Unexpected database failures return a generic error and correlation ID.
