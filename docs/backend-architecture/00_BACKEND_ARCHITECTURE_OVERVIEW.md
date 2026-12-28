# CoachMate Backend — Tổng quan kiến trúc

**Trạng thái:** Thiết kế Phase 1, chưa triển khai. Tài liệu này và bộ `00`–`09` là thiết kế đích để review trước Phase 2. Không có project backend, migration hay database mới được tạo trong Phase 1.

## 1. Bối cảnh và phạm vi

CoachMate hiện là demo React 19, TypeScript và Vite, dùng seed/localStorage. Backend đích là ASP.NET Core Web API .NET 10, PostgreSQL 18 và EF Core 10. Demo role switcher và giao dịch mô phỏng không phải cơ chế xác thực hay thanh toán thật.

Backend dự kiến phục vụ Student, Coach, Organizer và Admin trong một modular monolith. Sprint 1 chỉ triển khai Identity/Profile; Phase 1 này thiết kế kiến trúc toàn nền tảng để các sprint sau không tạo schema/API mâu thuẫn.

Thiết kế bao quát Identity, hồ sơ, Coach application, khóa học theo buổi cố định, đăng ký khóa học, chính sách hủy, payment/refund, giải đơn/đôi, scoring, match/court/referee, commission/payout, notification/system và ranh giới AI hỗ trợ. Các endpoint tương lai được mô tả nhưng không có implementation trong tài liệu này.

## 2. Nguyên tắc

1. **Một role hiện hành/user:** `STUDENT`, `COACH`, `ORGANIZER`, `ADMIN`; không có `user_roles`.
2. **Role do server quản lý:** đăng ký công khai chỉ tạo Student; Coach phải qua Admin approval; Admin cấp Organizer; không có public Admin/Organizer registration.
3. **Ranh giới module:** mỗi nghiệp vụ sở hữu invariant và use case của mình; module khác truy cập qua Application contract hoặc read model rõ ràng.
4. **PostgreSQL là nguồn sự thật:** foreign key, unique, check, transaction và optimistic concurrency bảo vệ state; UI không được là hàng rào quyền.
5. **Lịch sử tài chính bất biến:** tiền VND là số nguyên `BIGINT`; lưu snapshot policy/commission tại thời điểm giao dịch; không sửa để phản ánh rule mới.
6. **External side effect sau commit:** outbox phát notification/webhook jobs; không gọi payment/email provider trong transaction database.
7. **Không dùng polymorphic FK cho tiền:** mỗi payment target có FK có kiểu và check exactly-one.
8. **AI hỗ trợ, không có thẩm quyền nghiệp vụ:** AI không duyệt Coach, thu/hoàn tiền, sửa kết quả chính thức hoặc công bố giải.
9. **Không đưa LLM vào MVP theo mặc định:** năm thuật toán demo là deterministic; không lưu raw prompt/PII nếu chưa có retention/legal decision.
10. **Thiết kế migration trước khi triển khai:** review DBML, DDL, quyền DB và backup trước khi áp dụng migration.

## 3. Technology baseline

| Concern | Thiết kế |
|---|---|
| Runtime/API | ASP.NET Core Web API, .NET 10, REST `/api/v1`, controllers nhất quán |
| Persistence | EF Core 10 và Npgsql EF Core provider 10.x; PostgreSQL 18 |
| Validation | FluentValidation validators được gọi thủ công/asynchronous trong Application pipeline; không phụ thuộc gói ASP.NET auto-validation cũ |
| Authentication | JWT access token ngắn hạn, opaque refresh token rotation; refresh token qua Secure/HttpOnly cookie khi topology web được chốt |
| Logging | Serilog structured logging, correlation/trace id, redact PII/credential |
| API docs | OpenAPI/Swagger cho development; không public Swagger production mặc định |
| Tests | xUnit, unit tests và integration/API tests trên PostgreSQL riêng |
| Local database | PostgreSQL 18 cài native theo trạng thái môi trường hiện tại; Docker không cần thiết và không nằm trong workflow local này |

Giữ các package ở cùng major version với .NET/EF và khóa phiên bản thực tế trong implementation sprint. EF Core 10 và Npgsql provider 10.x có hỗ trợ version tương ứng theo tài liệu nhà cung cấp. FluentValidation nên được dùng qua validators và pipeline do ứng dụng gọi, tránh dựa vào ASP.NET automatic validation integration không còn là hướng được duy trì.

## 4. Solution và dependency direction

```mermaid
flowchart LR
  API[CoachMate.API<br/>HTTP, auth, composition] --> APP[CoachMate.Application<br/>use cases, contracts, DTOs]
  INF[CoachMate.Infrastructure<br/>EF Core, PostgreSQL, providers] --> APP
  INF --> DOMAIN[CoachMate.Domain<br/>entities, invariants]
  APP --> DOMAIN
  U[Unit Tests] --> DOMAIN
  U --> APP
  IT[Integration Tests] --> API
  IT --> INF
  IT --> DB[(PostgreSQL test DB)]
```

`Domain` không phụ thuộc project khác. `Application` phụ thuộc `Domain`. `Infrastructure` triển khai abstraction của `Application` và ánh xạ Domain. `API` là composition root, phụ thuộc `Application` và đăng ký `Infrastructure`. Domain không tham chiếu EF Core/Npgsql/ASP.NET.

## 5. Module boundaries

| Module | Sở hữu | Use cases chính |
|---|---|---|
| Identity | User, profiles, refresh sessions, coach applications, audit | register/login/refresh/logout, application review, suspend/reactivate, role grant |
| Courses | Course, fixed sessions, enrollment, reviews | create/publish course, browse, reserve/enroll, cancel, complete/review |
| Payments | payment attempts, provider events, refunds | create intent, verified settlement, idempotent webhook, refund lifecycle |
| Tournaments | tournament/category/registration/member | create, register single/doubles, review entries |
| Competition | scoring rules, courts, referees, matches/sets | generate bracket, schedule, submit/confirm/publish result |
| Finance | commission rules, ledger, payouts | snapshot rates, ledger posting, payout batch/reconcile |
| Notifications/System | inbox, outbox, settings, idempotency | reliable event dispatch, user inbox, operational configuration |
| AI Support | deterministic recommendation/forecast/Elo/assistant | role-scoped explanation or prediction only; no authoritative writes |

Initially, use one `AppDbContext` and one database. Module ownership lives in Application/Domain naming, use case contracts and EF configurations, not separate databases. Split database or deployable only after independent scale/ownership is demonstrated.

## 6. Non-functional and operational baseline

- UTC `timestamptz`; dates/times use venue timezone where human schedule is involved.
- Pagination is bounded, stable and deterministic; sort parameters are allow-listed.
- Every write endpoint has validation, explicit authorization, state transition, concurrency policy and an idempotency decision.
- `ProblemDetails` uses stable machine code and trace ID; no SQL/stack traces or credentials returned.
- Health: liveness is process-only; readiness checks database dependency without exposing connection detail.
- Secrets reside in User Secrets locally or secret manager/environment in deployed environments. No password/JWT signing key in Git.
- Migrations are explicit deployment operations, not concurrent web startup side effects.

## 7. Assumptions and review gates

- Existing frontend behavior is evidence of current demo behavior, not proof of production identity or settlement policy.
- Confirmed target rules in the Phase 1 prompt supersede prototype doubles partner free-text and simulated payment behavior.
- Organizer ownership is modeled as one owning Organizer per tournament; collaboration/team delegation remains an open decision.
- Email verification, payment provider, local timezone default, payout approval workflow and policy authoring permissions require confirmation before the affected module ships.
- DBML captures structural keys/indexes/checks. PostgreSQL partial indexes, deferred constraint triggers and range exclusion constraints are annotated where DBML cannot fully express the operational DDL.

## 8. Official technology references

- [EF Core releases and support](https://learn.microsoft.com/ef/core/what-is-new)
- [Npgsql EF Core 10 release notes](https://www.npgsql.org/efcore/release-notes/10.0.html)
- [ASP.NET Core JWT bearer guidance](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)
- [FluentValidation with ASP.NET Core](https://docs.fluentvalidation.net/en/latest/aspnet.html)
- [DBML syntax: checks, indexes and references](https://dbml.dbdiagram.io/docs/)
