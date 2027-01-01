# HRMS SaaS — Production Master Plan

**Status:** Source of truth for this repo.  
**Owner:** Suryansh Sharma (solo).  
**Written:** 29 December 2026.  
**Supersedes for execution:** [history/hrms-final-plan.md](history/hrms-final-plan.md), [history/hrms-evolution-path.md](history/hrms-evolution-path.md), and the two-developer Phase 0 PDF. Those files stay in [history/](history/) as history.

This is the build plan for a production-shaped, multi-tenant HRMS that one person can finish, demo, deploy, and defend in a product-company interview.

---

## 1. How to use this document

1. Read sections 2–8 once. Those decisions are locked. Do not reopen them mid-phase.
2. Build in phase order. Each phase has a definition of done. Do not start the next phase until the current one is green.
3. Before any UI work, read [../DESIGN.md](../DESIGN.md). That file is the visual source of truth.
4. Every ticket is marked **You**, **AI**, or **Split**. Follow [AGENT_INSTRUCTIONS.md](AGENT_INSTRUCTIONS.md):
   - **You** — you write the business logic. The assistant gives concepts, a skeleton, and pitfalls, then reviews when you say `check`.
   - **AI** — the assistant writes boilerplate, wiring, config, and test harnesses.
   - **Split** — you write the core logic; the assistant does the rest.
5. After each phase, update the checkboxes in section 22 and the README roadmap.
6. When you say `what next`, the next unchecked ticket in the current phase is the answer.

---

## 2. Current repo state (honest)

As of this plan, the product is a scaffold, not an app.

| Area | What exists | What does not exist |
|---|---|---|
| Backend | [.NET 10 Web API](../HrmsBackend/src/Api/Program.cs) with `GET /` and `GET /api/health`. EF Core + Npgsql packages are referenced. | `DbContext`, migrations, `appsettings`, auth, tenancy, controllers, module code |
| Modules | Empty folders: Identity, Organization, Attendance, Payroll, Ticketing, Shared | Employee folder, any entities or services |
| Frontend | Vite + React 19 + TypeScript starter. Tailwind is wired. MUI is installed and unused. | Router, TanStack Query, auth, pages, design system |
| Ops | None | Docker, Compose, CI, env templates, tests |
| Docs | Current plan and working instructions in `docs/`. Older roadmaps in `docs/history/`. | This master plan is the first solo execution plan |

The README now matches this scaffold status and points here. Implementation starts at Phase 0.

---

## 3. Why the old plans are replaced

The docs disagree because they were written for different teams and different first customers.

| Source | First ship | Team | Problem for you now |
|---|---|---|---|
| Original architecture + attendance schema | Attendance MVP in 1–2 months | 2 developers | Right product instinct, but skipped org structure and a real identity model |
| Revised product roadmap | Identity → Org → Employee → Ticketing | Unspecified | Correct foundation, but 4–6 months before a client can click anything |
| [history/hrms-final-plan.md](history/hrms-final-plan.md) | Ticketing in 8 weeks | 2 developers, vertical split | Built for two people selling a helpdesk. You are solo. Ticketing is not the HRMS demo. |
| [history/hrms-evolution-path.md](history/hrms-evolution-path.md) | Spring Boot after Release 1 | 2 developers | Correct extraction principle, but Spring Boot would appear too late for interviews |
| Phase 0 PDF | Attendance in 3 weeks | Karan + teammate | Useful tenant/auth details, wrong team and wrong git flow |

**Failure mode this plan avoids:** spending months on platform ceremony, or shipping a ticketing tool that does not look like an HRMS.

**What this plan keeps from the old docs:**

- Shared-schema multi-tenancy with `OrganizationId` on every tenant table
- Tenant resolved on the server from the JWT, never from the client
- Employee ≠ User
- Modular monolith, not microservices for the core
- Feature-sliced React
- Design tokens and one visual language
- Notification as the first extracted service, with its own database
- Transactional outbox, at-least-once delivery, consumer idempotency
- Extract leaves, not roots

**What this plan changes:**

- Solo sequencing, not a two-dev split
- Attendance + leave ships before ticketing
- TanStack Query + Zustand, because this app is almost entirely server state
- Spring Boot starts as a thin slice in Phase 1, not after Release 1
- Tickets are written so you can explain every business rule you commit

---

## 4. Locked decisions

Do not reopen these unless a phase exit gate fails for a technical reason.

| Decision | Choice | Why |
|---|---|---|
| Core backend | ASP.NET Core 10 modular monolith | Repo, packages, and your current production work are already on this stack. Rewriting the core to Spring Boot doubles the solo timeline. |
| Second backend | Spring Boot notification service | Real service, own database, own deploy. Gives a Spring Boot interview story without making identity a network hop. |
| Database | PostgreSQL, shared schema, `OrganizationId` column | Standard SMB SaaS isolation. Cheap to run. Painful to retrofit if skipped. |
| Tenant resolution | Login-based, claim in JWT. Subdomain-ready. | Faster to build. A second `ITenantResolver` can read the host later. |
| RBAC | Role enum + permission **constants** checked by policy | Admin / HRAdmin / Manager / Agent / Employee. Permission names exist from day one, so a later permission table is a data migration. |
| Org depth | Departments, designations, locations in Release 1 | Employees, desks, and attendance reports all need them. Retrofitting in week 8 is worse. |
| Employee vs User | Separate tables. `Employees.UserId` is nullable. | An employee can exist with no login. Common for SMB clients. |
| First business module | Attendance + leave | This is an HRMS. Check-in, leave approval, and timezone rules are the demo. |
| Ticketing | Release 1, after attendance | Still in the revised roadmap and the empty module folders. Gives a state-machine story. |
| Payroll | Release 2 | PF / ESI / PT is a product of its own. Attendance must be correct first. |
| Frontend server state | TanStack Query | Lists, details, lookups, and dashboards are server state. Query keys and invalidation are enough; Redux is not required. |
| Frontend client state | Zustand auth/session store only | Everything else is server state. No Redux in this app. |
| UI | Tailwind CSS + shadcn/ui. Visual spec is [DESIGN.md](../DESIGN.md). Remove unused MUI. | One design system. Light operations UI, dark sidebar, one accent. Not PrepTrack, not a getdesign.md marketing template. |
| Backend pattern | Controller → Service → EF Core | No generic repository. No MediatR on every endpoint. CQRS-lite only for dashboard and list projections. |
| Messaging | RabbitMQ | Enough for notification. Kafka only if replay or stream processing becomes real. |
| Delivery guarantee | At-least-once + idempotent consumer | Exactly-once is not worth the cost here. |
| Notification database | Separate database `hrms_notifications` | A shared database is how a "microservice" stays coupled. |
| Deploy for Release 1 | Docker Compose locally. Azure App Service or a Linux VM + managed Postgres for the public demo. | Matches infra you have already run. Kubernetes waits. |
| Git | `feature/<ticket>-<name>` → `develop` → `main`. PRs target `develop`. | Matches your usual flow. Never open a feature PR straight into `main`. |

**Skip in Release 1:** payroll, SLA, attachments, email-from-the-monolith, AI, Kubernetes, Kafka, database-per-tenant, full CQRS, generic `IRepository<T>`, Redis, subdomain tenancy, mobile apps.

---

## 5. Product scope

### 5.1 What Release 1 must do

A new organisation can:

1. Self-register and get an Admin user.
2. Log in, refresh the session, reset a password, and invite users.
3. Set timezone, departments, designations, and locations.
4. Add employees, link a login, transfer, and assign a manager.
5. Let an employee check in and check out, request leave, and let a manager approve it.
6. Configure two support desks and run a ticket from Open to Closed, with comments and history.
7. Receive an in-app notification and an email when a ticket is assigned or leave is approved.
8. See a dashboard and an audit log.
9. Prove, with an automated test, that Org A cannot read Org B's data.

### 5.2 Roles

| Role | Typical person | Release 1 powers |
|---|---|---|
| Admin | Org owner | Everything inside the org, including users and settings |
| HRAdmin | HR | Employees, org structure, attendance reports, leave policies |
| Manager | People manager | Own team attendance, leave approval, tickets they can see |
| Agent | Desk agent | Assigned tickets, internal notes |
| Employee | Staff with a login | Own profile, check-in, own leave, own tickets |

Platform Super Admin is deferred. Release 1 has no cross-org operator console.

### 5.3 Permission constants (day one)

Store these as constants, not as a database table.

```
ORG_VIEW, ORG_UPDATE, ORG_SETTINGS_UPDATE
USER_VIEW, USER_INVITE, USER_UPDATE, USER_DEACTIVATE, USER_ROLE_CHANGE
DEPT_MANAGE, DESIGNATION_MANAGE, LOCATION_MANAGE
EMPLOYEE_VIEW, EMPLOYEE_CREATE, EMPLOYEE_UPDATE, EMPLOYEE_DEACTIVATE, EMPLOYEE_IMPORT
ATTENDANCE_CHECK, ATTENDANCE_VIEW_SELF, ATTENDANCE_VIEW_TEAM, ATTENDANCE_VIEW_ALL, ATTENDANCE_EXPORT
LEAVE_REQUEST, LEAVE_VIEW_SELF, LEAVE_APPROVE, LEAVE_TYPE_MANAGE
DESK_MANAGE, TICKET_CREATE, TICKET_VIEW_SELF, TICKET_VIEW_DESK, TICKET_VIEW_ALL
TICKET_ASSIGN, TICKET_UPDATE, TICKET_COMMENT, TICKET_INTERNAL_NOTE
DASHBOARD_VIEW, AUDIT_VIEW
NOTIFICATION_TEMPLATE_MANAGE
```

`GET /api/v1/auth/me` returns the caller's permission list. The UI hides buttons with `usePermission()`. The API is the real gate.

### 5.4 Release map

| Release | Contents | Done when |
|---|---|---|
| **R1** | Foundation, identity, org, employees, attendance, leave, ticketing MVP, notifications, dashboard, audit, Docker, CI, public demo | Exit criteria in section 21 |
| **R1.1** | Attachments, SLA, escalation, ticket analytics, saved filters | After R1 is deployed and demoable |
| **R2** | Payroll: salary structure, processing, payslips, PF / ESI / PT | After attendance data is trusted |
| **Later** | AI assistant, mobile, Tally / Zoho, performance, OKRs | Only after R2 |

---

## 6. Architecture

### 6.1 Runtime shape

```mermaid
flowchart LR
  Browser[React_TanStack_Query] --> Proxy[Nginx_or_Vite_proxy]
  Proxy --> Api[ASPNET_Modular_Monolith]
  Proxy --> Notify[SpringBoot_Notification]
  Api --> PgMain[(Postgres_hrms)]
  Api --> Outbox[(outbox_messages)]
  Outbox --> Publisher[OutboxPublisher]
  Publisher --> Rabbit[RabbitMQ]
  Rabbit --> Notify
  Notify --> PgNotify[(Postgres_hrms_notifications)]
  Notify --> Smtp[SMTP_Mailtrap_or_SES]
```

The browser talks to **one origin**. In development, Vite proxies `/api/v1/*` to the .NET API, except `/api/v1/notifications/*` and `/api/v1/notification-*`, which go to Spring Boot. In production, Nginx or YARP does the same split. The React app never holds two tokens and never handles CORS for a second host.

### 6.2 Why this split

- Identity, employees, attendance, and tickets need transactions and joins. They stay in one process and one database.
- Notification is asynchronous, failure is non-fatal, and nothing holds a foreign key into it. It is the correct first extraction.
- Employee and Identity stay in the monolith. They are roots. Extracting them first is how multi-tenant systems leak data.

### 6.3 Request path (.NET)

```
HTTP
  → CorrelationId middleware
  → Exception handler
  → Authentication (JWT)
  → TenantResolution middleware (OrganizationId from token)
  → Authorization policy
  → Controller (transport + validation only)
  → Service (business rules, transaction)
  → AppDbContext (global tenant filter)
  → PostgreSQL
```

Controllers do not contain SQL or workflow rules. Services do not read `HttpContext`. Repositories are not added as a generic wrapper around EF Core. `AppDbContext` is the unit of work.

### 6.4 Module rules (load-bearing)

These cost nothing now and are the entire preparation for later extraction:

1. Each module owns its entities, services, controllers, and DI registration.
2. No cross-module foreign keys. Reference another module's row by ID only.
3. No module reads another module's tables. Go through the owning module's service or a `/Shared/Contracts` lookup.
4. Every tenant-scoped table has a real `OrganizationId` column, never inferred through a join.
5. `/Shared/Contracts` stays DTOs and interfaces. No business logic.
6. The server sets `OrganizationId` from the token. Request bodies never carry a trusted tenant id.

### 6.5 Target folder structure

```
HRMS-SaaS-Product/
├── hrms-frontend/
├── HrmsBackend/
│   ├── src/
│   │   ├── Api/
│   │   ├── Modules/
│   │   │   ├── Identity/
│   │   │   ├── Organization/
│   │   │   ├── Employee/
│   │   │   ├── Attendance/
│   │   │   ├── Ticketing/
│   │   │   └── Payroll/          (empty until R2)
│   │   └── Shared/
│   │       ├── Contracts/
│   │       └── Infrastructure/
│   └── tests/
│       ├── Hrms.UnitTests/
│       └── Hrms.IntegrationTests/
├── notification-service/         (Spring Boot, Gradle Kotlin DSL)
├── deploy/
│   ├── docker-compose.yml
│   ├── nginx/
│   └── Dockerfiles
├── docs/
└── .github/workflows/
```

Inside a .NET module, keep it flat:

```
/Modules/Attendance
  /Controllers
  /Services
  /Entities
  /Dtos
  /Policies          -> pure rules, no EF, no HTTP
  AttendanceModule.cs
```

`AttendanceModule.cs` registers that module's services. `Program.cs` calls each module's registration method and stays small.

---

## 7. Design patterns you must be able to defend

Use a pattern only where this table names it. If an interviewer asks "why not X everywhere?", the answer is in the Why column.

| Pattern | Where it lives | Why it is here | Why it is not everywhere |
|---|---|---|---|
| Modular monolith | `/Modules/*` | One deploy, real boundaries | Microservices for CRUD would add tenant bugs and ops cost |
| Vertical slice | Feature folders on both sides | A module can ship without touching others | Classic `/Controllers` + `/Services` across the whole app becomes a merge pile |
| Multi-tenant global filter | `AppDbContext` + `ITenantScoped` | Isolation is structural | Per-query `Where(OrganizationId)` is forgotten once |
| Server-side tenant resolution | `TenantResolutionMiddleware` | Client tenant ids are a breach | Subdomain can be added later as a second resolver |
| Policy object | `LeaveOverlapPolicy`, `TicketTransitionPolicy` | Rules are unit-testable without a database | Putting transitions in the controller hides the state machine |
| State machine | Ticket status, leave status | Interviewers ask "what transitions are illegal?" | Free-form status strings become production bugs |
| CQRS-lite | Dashboard and list queries | Read models are projections, not entity graphs | Write paths stay simple service methods |
| Unit of Work | `AppDbContext.SaveChangesAsync` | One transaction for business row + outbox row | A second UoW abstraction adds nothing on top of EF |
| Outbox | `outbox_messages` + `OutboxPublisher` | No dual write to Postgres and RabbitMQ | Publishing inside the request handler loses or duplicates events |
| Idempotent consumer | `processed_events` in Spring | At-least-once delivery will replay | Exactly-once brokers are a distraction here |
| Refresh token rotation | `RefreshTokens` hashed, `ReplacedByTokenId` | Stolen refresh tokens can be revoked | Stateless JWT-only logout is a lie |
| Query keys | TanStack Query key factory | Lists and details stay consistent after mutations | Hand-rolled `useEffect` fetching does not scale across screens |
| Adapter | `IEmailSender` in Spring, log-only in dev | Local runs need no real SMTP keys | Calling SMTP from the consumer couples retry to the broker |
| Gateway / reverse proxy | Nginx or YARP | One origin, one auth scheme | The SPA should not know there are two backends |

**Patterns deliberately not used in R1:** Event sourcing, saga orchestration, generic repository, MediatR for every command, database-per-tenant, API gateway product (Kong), service mesh.

---

## 8. Multi-tenancy and security

### 8.1 Tenant rules

- Shared database, shared schema.
- Every tenant-scoped entity implements `ITenantScoped` with `OrganizationId`.
- `AppDbContext` applies a global query filter once, for every such entity.
- `SaveChanges` stamps `OrganizationId` from `ICurrentUser` on insert. It rejects an update that tries to change `OrganizationId`.
- JWT claims: `sub` (user id), `org_id`, `role`. Do **not** put `EmployeeId` in the JWT. Resolve the employee from `UserId` when a self-service endpoint needs it.
- Login, register, refresh, forgot-password, and health are the only anonymous endpoints.
- Integration tests must include: Org A token + Org B ticket id → 404, not 403. 404 does not confirm the row exists.

### 8.2 Auth rules

- Passwords hashed with ASP.NET `PasswordHasher<T>` (or Argon2 if you later standardise on it). Never store plaintext.
- Access token lifetime: 15 minutes.
- Refresh token: random bytes, stored as a hash, rotated on every refresh, old token revoked and pointed at `ReplacedByTokenId`.
- Reuse of a revoked refresh token revokes the whole chain for that user. That is the theft signal.
- Password change and deactivate revoke all refresh tokens for that user.
- Rate-limit login, register, and forgot-password.
- Never log tokens, password hashes, or reset links.

### 8.3 Authorization rules

- Policies check permission constants, not role names scattered through controllers.
- A Manager can approve leave only for direct reports, unless they also have `ATTENDANCE_VIEW_ALL`.
- Internal ticket notes are visible only with `TICKET_INTERNAL_NOTE`.
- UI hiding is convenience. Every mutating endpoint re-checks the permission.

### 8.4 Input and query rules

- FluentValidation on every request DTO.
- Parameterised queries only.
- Whitelist sort columns. Never interpolate `sort=` into SQL.
- Escape `LIKE` wildcards in search.
- Paginate every list. Default `pageSize=25`, max `100`.

---

## 9. Data model

All ids are `uuid`. All timestamps are `timestamptz`. Soft delete is `DeletedAt` where noted. Unique constraints always include `OrganizationId` for tenant-scoped natural keys.

### 9.1 Platform tables (`hrms`)

**Organizations**

| Column | Type | Notes |
|---|---|---|
| Id | uuid PK | |
| Name | varchar(200) | |
| Slug | varchar(80) unique | Subdomain-ready |
| Status | varchar(20) | Active, Suspended, Inactive |
| TimeZone | varchar(64) | IANA, default `Asia/Kolkata` |
| CreatedAt | timestamptz | |

**OrganizationSettings**

| Column | Type | Notes |
|---|---|---|
| OrganizationId | uuid PK/FK | |
| DateFormat | varchar(20) | |
| WorkingDays | varchar(20) | e.g. `Mon-Fri` |
| FiscalYearStartMonth | int | 1–12 |

**Users**

| Column | Type | Notes |
|---|---|---|
| Id | uuid PK | |
| OrganizationId | uuid | |
| Email | varchar(255) | Unique per org, case-insensitive |
| PasswordHash | varchar(255) | |
| Role | varchar(20) | Admin, HRAdmin, Manager, Agent, Employee |
| IsActive | boolean | |
| MustChangePassword | boolean | True after invite |
| CreatedAt | timestamptz | |
| DeletedAt | timestamptz null | Soft delete |

**RefreshTokens**

| Column | Type | Notes |
|---|---|---|
| Id | uuid PK | |
| UserId | uuid FK | |
| TokenHash | varchar(255) | Hash only |
| ExpiresAt | timestamptz | |
| CreatedAt | timestamptz | |
| RevokedAt | timestamptz null | |
| ReplacedByTokenId | uuid null | Rotation chain |

**Departments / Designations / Locations**

Each has `Id`, `OrganizationId`, `Name`, `IsActive`, `CreatedAt`. Unique `(OrganizationId, Name)` where not deleted. Delete is blocked if an employee still references the row.

**Employees**

| Column | Type | Notes |
|---|---|---|
| Id | uuid PK | |
| OrganizationId | uuid | |
| UserId | uuid null | Optional login link |
| EmployeeCode | varchar(50) | Unique per org |
| FullName | varchar(200) | |
| Email | varchar(255) | |
| Phone | varchar(20) null | |
| DateOfJoining | date | |
| DepartmentId | uuid | ID only, no cross-module FK required if you prefer; a real FK inside the same database is acceptable in R1 because both tables live in `hrms`. Document the choice. Prefer a real FK while both modules share one database. |
| DesignationId | uuid | |
| LocationId | uuid | |
| ReportingManagerId | uuid null | Self-ref |
| EmploymentType | varchar(20) | FullTime, PartTime, Contract, Intern |
| Status | varchar(20) | Active, Inactive, Exited |
| ExitDate | date null | |
| CreatedAt | timestamptz | |

**AttendanceRecords**

| Column | Type | Notes |
|---|---|---|
| Id | uuid PK | |
| OrganizationId | uuid | |
| EmployeeId | uuid | |
| Date | date | Org-local date, not UTC date |
| CheckInTime | timestamptz null | |
| CheckOutTime | timestamptz null | |
| Status | varchar(20) | Present, Absent, HalfDay, OnLeave |
| Notes | varchar(500) null | |
| Unique | `(OrganizationId, EmployeeId, Date)` | Prevents double check-in |

**LeaveTypes**

| Column | Type | Notes |
|---|---|---|
| Id | uuid PK | |
| OrganizationId | uuid | |
| Name | varchar(100) | Unique per org |
| DefaultDaysPerYear | int | |
| IsActive | boolean | |

**LeaveRequests**

| Column | Type | Notes |
|---|---|---|
| Id | uuid PK | |
| OrganizationId | uuid | |
| EmployeeId | uuid | |
| LeaveTypeId | uuid | |
| StartDate | date | |
| EndDate | date | `EndDate >= StartDate` |
| Reason | varchar(500) null | |
| Status | varchar(20) | Pending, Approved, Rejected, Cancelled |
| ApprovedByUserId | uuid null | |
| CreatedAt | timestamptz | |

Leave balance in R1 is computed: `DefaultDaysPerYear - approved days used in the calendar year`. No balance table until carry-forward exists.

**SupportDesks, DeskAgents, TicketCategories, Tickets, TicketComments, TicketHistory**

Carry these from the ticketing plan, all with `OrganizationId`:

- Ticket number: `TKT-{SLUG}-{SEQ}`, unique per org
- Status: Open, InProgress, Waiting, Resolved, Closed
- Priority: Low, Medium, High, Urgent
- Comments: `IsInternal` flag
- History: every status, assignment, priority, and desk change

**AuditLogs**

`Id`, `OrganizationId`, `UserId`, `EntityType`, `EntityId`, `Action`, `Payload` jsonb, `CorrelationId`, `CreatedAt`.

**OutboxMessages**

| Column | Type | Notes |
|---|---|---|
| Id | uuid PK | |
| OrganizationId | uuid | |
| EventType | varchar(100) | |
| RoutingKey | varchar(200) | |
| Payload | jsonb | Full envelope |
| CorrelationId | varchar(100) | |
| OccurredAt | timestamptz | |
| ProcessedAt | timestamptz null | |
| AttemptCount | int | |
| LastError | text null | |

Index: `(ProcessedAt) WHERE ProcessedAt IS NULL`.

### 9.2 Notification tables (`hrms_notifications`)

Owned only by the Spring Boot service. No foreign keys into `hrms`. IDs only.

- `notification_templates` — org override or platform default (`organization_id` nullable)
- `notification_preferences` — unique `(organization_id, user_id, event_type, channel)`
- `notifications` — inbox + delivery state: PENDING, SENT, FAILED, SUPPRESSED
- `processed_events` — `event_id` PK, idempotency

`organization_id` is on every row. Tenant scope must survive the service boundary.

### 9.3 Indexes that matter

For every tenant-scoped list:

- `(OrganizationId, CreatedAt DESC)`
- `(OrganizationId, Status)` where status is filtered
- Attendance: unique `(OrganizationId, EmployeeId, Date)` plus `(OrganizationId, Date)`
- Tickets: `(OrganizationId, DeskId, Status)`, `(OrganizationId, AssigneeEmployeeId)`
- Users: unique `(OrganizationId, lower(Email))`

---

## 10. API catalogue (Release 1)

Base path: `/api/v1`. Response envelope:

```json
{
  "success": true,
  "data": {},
  "error": null,
  "correlationId": "..."
}
```

Paged lists return `data: { items, page, pageSize, totalCount }`.

Validation errors return `success: false` and field errors. Unauthenticated: 401. Authenticated but not allowed: 403. Missing or cross-tenant row: 404.

### 10.1 Identity

```
POST   /auth/register-organization
POST   /auth/login
POST   /auth/refresh
POST   /auth/logout
POST   /auth/forgot-password
POST   /auth/reset-password
POST   /auth/change-password
GET    /auth/me

GET    /users
POST   /users
GET    /users/{id}
PUT    /users/{id}
PATCH  /users/{id}/status
PATCH  /users/{id}/role
POST   /users/{id}/resend-invite
DELETE /users/{id}

GET    /roles
GET    /permissions
```

### 10.2 Organization

```
GET/PUT  /organization
GET/PUT  /organization/settings

GET/POST           /departments
GET/PUT/DELETE     /departments/{id}
GET                /departments/lookup

Same six verbs + lookup for /designations and /locations
```

### 10.3 Employees

```
GET/POST           /employees
GET/PUT            /employees/{id}
PATCH              /employees/{id}/status
POST/DELETE        /employees/{id}/link-user
PATCH              /employees/{id}/transfer
PATCH              /employees/{id}/reporting-manager
GET                /employees/{id}/direct-reports
GET                /employees/lookup
GET                /employees/export
POST               /employees/import
```

Import is dry-run first, then commit. Never insert a partial file silently.

### 10.4 Attendance and leave

```
POST   /attendance/check-in
POST   /attendance/check-out
GET    /attendance/today
GET    /attendance/me
GET    /attendance                 -> HR/manager filters: date, departmentId, status
GET    /attendance/admin/today
GET    /attendance/export

GET/POST           /leave-types
PUT/DELETE         /leave-types/{id}

POST   /leave-requests
GET    /leave-requests/mine
GET    /leave-requests/pending
GET    /leave-requests
PUT    /leave-requests/{id}/approve
PUT    /leave-requests/{id}/reject
PUT    /leave-requests/{id}/cancel
GET    /leave-requests/balances
```

Check-in converts `UtcNow` to the org timezone before choosing `Date`. A second check-in on the same local date is 409.

### 10.5 Ticketing

```
CRUD   /desks
GET/POST/DELETE    /desks/{id}/agents
CRUD   /ticket-categories          -> ?deskId=

POST   /tickets
GET    /tickets
GET    /tickets/my
GET    /tickets/assigned-to-me
GET/PUT /tickets/{id}
PATCH  /tickets/{id}/status
PATCH  /tickets/{id}/priority
PATCH  /tickets/{id}/assign
PATCH  /tickets/{id}/desk
GET    /tickets/{id}/history
GET    /tickets/{id}/allowed-transitions
GET/POST /tickets/{id}/comments
PUT/DELETE /tickets/{id}/comments/{cid}
```

Workflow: `OPEN → IN_PROGRESS → WAITING → RESOLVED → CLOSED`, plus `RESOLVED → OPEN` (reopen) and admin `* → CLOSED`. The UI renders buttons from `allowed-transitions`. It does not hardcode the graph.

### 10.6 Dashboard and audit

```
GET    /dashboard/summary
GET    /dashboard/attendance-today
GET    /dashboard/tickets-by-desk
GET    /dashboard/recent-activity
GET    /audit-logs
```

### 10.7 Notification service (Spring Boot)

```
GET    /notifications/inbox
PATCH  /notifications/{id}/read
PATCH  /notifications/read-all
GET    /notifications/unread-count

GET/POST/PUT/DELETE  /notification-templates
POST                 /notification-templates/preview

GET/PUT  /notification-preferences

GET    /actuator/health
```

`POST /notifications/send` is internal, service-auth only. The browser never calls it.

---

## 11. Backend implementation notes (.NET)

### 11.1 Projects

Phase 0 splits the current single `Api` project into:

- `Api` — host
- One project per module, or folders inside `Api` if you want less ceremony

**Recommendation for a solo repo:** keep modules as folders inside the solution, but give each module its own `.csproj` only if compile-time boundaries start to slip. Folder modules are enough for R1 if architecture tests forbid cross-module entity references.

Add:

- `Hrms.UnitTests` — policies and pure date/leave math
- `Hrms.IntegrationTests` — Testcontainers Postgres, auth, tenant isolation

### 11.2 Cross-cutting types

- `ITenantScoped`
- `ICurrentUser` — UserId, OrganizationId, Role, Permissions
- `ICurrentEmployeeAccessor` — EmployeeId from UserId, or null
- `ApiResponse<T>`, `PagedResult<T>`
- Global exception handler
- FluentValidation pipeline
- Serilog + correlation id
- `/health` checks Postgres, not a static JSON blob

### 11.3 Time

- Store UTC.
- Attendance `Date` is the org-local calendar date.
- UI formats with the org timezone from settings. No raw `toLocaleString()` in feature code.
- Leave dates are `date`, not timestamps.

### 11.4 Attendance rules (you write these)

- Check-in creates today's row or fails if one already has `CheckInTime`.
- Check-out requires today's check-in and no existing check-out.
- Approved leave covering today marks or blocks check-in. Pick one rule and test it: **recommended** — approved leave blocks check-in and the daily status is `OnLeave`.
- Half-day is out of R1 unless a leave type needs it. Do not invent it in the UI first.

### 11.5 Leave rules (you write these)

- `EndDate >= StartDate`
- No overlap with another Pending or Approved request for the same employee
- Balance must cover the requested working days
- Only Pending can be approved, rejected, or cancelled
- Manager approval is limited to direct reports unless the caller has org-wide attendance rights

### 11.6 Ticket rules (you write these)

- Transitions only through `TicketTransitionPolicy`
- Assignee must be an agent of the ticket's desk
- Internal comments require `TICKET_INTERNAL_NOTE`
- Every status, assign, priority, and desk change writes `TicketHistory`

---

## 12. Frontend architecture

### 12.1 Stack

| Concern | Choice |
|---|---|
| Build | Vite + React 19 + TypeScript strict |
| Routing | React Router data routers |
| Server state | TanStack Query |
| Client state | Zustand auth/session store |
| Forms | React Hook Form + Zod |
| HTTP | Axios instance + interceptors, with a shared refresh mutex |
| Styling | Tailwind CSS + CSS variables |
| Components | shadcn/ui |
| Tables | TanStack Table inside `<DataTable>` |
| Dates | date-fns + org timezone helper |
| Toasts | sonner |
| Tests | Vitest + React Testing Library + MSW |

Remove `@mui/material`, `@mui/icons-material`, `@emotion/react`, and `@emotion/styled` in Phase 0.

### 12.2 Folder structure

```
/src
  /app
    router.tsx
    queryClient.ts
    providers.tsx
    /layouts
      AppShell.tsx
      AuthLayout.tsx
  /features
    /auth
    /users
    /organization
    /employees
    /attendance
    /leave
    /tickets
    /desks
    /notifications
    /dashboard
    /audit
  /shared
    /components
    /ui
    /api            -> axios instance, refresh mutex, error normaliser
    /stores         -> authStore.ts (Zustand)
    /hooks
    /lib
    /types
    /constants
  /styles
    tokens.css
    globals.css
```

Each feature owns `api/`, `components/`, `pages/`, `schemas/`, `types/`, and `index.ts`.

**Rule:** features never import from each other. An employee picker used by tickets lives in `/shared/components` and calls `/employees/lookup`.

### 12.3 TanStack Query design

One `QueryClient` for the app. Each feature owns a query-key factory and hooks such as `useEmployees()`, `useEmployee(id)`, `useCreateEmployee()`.

Key shape:

```
['employees', 'list', filters]
['employees', 'detail', id]
['employees', 'lookup']
['auth', 'me']
```

Use the same pattern for users, org structure, attendance, leave, desks, tickets, dashboard, audit, and notifications.

Rules:

1. One `QueryClient`. Do not create a second client inside a feature.
2. List keys include the filter object so page, search, and sort changes fetch the right cache entry.
3. Mutations invalidate the list key and the affected detail key.
4. Lookups use a long `staleTime` (for example 1 hour).
5. `GET /auth/me` is a query. Login writes the session into the Zustand auth store, then invalidates `['auth', 'me']`.
6. Logout calls `queryClient.clear()` so the next user never sees the previous user's cache.
7. 401 triggers one in-flight refresh. Queued requests retry once. A second failure clears the session and sends the user to login.
8. Access token lives in memory. Refresh token lives in an `httpOnly` cookie if the API can set it; otherwise in memory plus a carefully scoped storage choice documented in the auth ticket. Prefer cookie for the refresh token when the SPA and API share a site in production.
9. URL search params own list state: `?page=&pageSize=&sort=&q=&filter…`.
10. Feature hooks wrap `useQuery` / `useMutation`. Pages do not call Axios directly.

Example cache behaviour you should be able to explain:

- Approving leave invalidates `['leave-requests']`, that request id, `['attendance']`, and `['dashboard']`.
- Assigning a ticket invalidates `['tickets']`, that ticket id, and `['notifications', 'unread-count']`.

### 12.4 Shared UI contract

| Component | Job |
|---|---|
| `PageHeader` | Title, breadcrumb, primary action |
| `DataTable` | Sort, page, empty state, sticky header |
| `FilterBar` | Search + chips, synced to URL |
| `StatusBadge` | Status or priority token, never a raw colour |
| `FormField` | Label, control, error |
| `ConfirmDialog` | Destructive actions |
| `EntityDrawer` | Right-side detail |
| `DataState` | Loading / empty / error |
| `Timeline` | Ticket history, leave history |
| `UserAvatar` | Initials fallback |
| `EmptyState` | Title, description, action |

An ESLint rule bans hex colours and raw `px` font sizes inside `/features/**`.

### 12.5 Design tokens

The visual source of truth is [DESIGN.md](../DESIGN.md), written in the DESIGN.md / awesome-design.md format. Phase 0 copies those tokens into `hrms-frontend/src/styles/tokens.css`. Feature code never hardcodes colour, radius, or type size.

Locked look: light canvas `#F4F5F7`, white surfaces, near-black sidebar `#0B0D12`, one primary `#3B6FF5`, Inter 14px body, hairline borders, no glow. Status colours live only in `DESIGN.md`.

Interaction rules: primary action top-right, `pageSize=25`, toast on every mutation, submit button spinner, org timezone formatting, Radix dialogs, skeletons that match the content shape.

---

## 13. Spring Boot notification service

### 13.1 Stack

Check the current Spring Boot major before scaffolding. Prefer the current stable line (Boot 4 if that is what you are already using on other projects; otherwise Boot 3.5+). Java 21.

| Concern | Choice |
|---|---|
| Persistence | Spring Data JPA + PostgreSQL `hrms_notifications` |
| Migrations | Flyway |
| Messaging | Spring AMQP + RabbitMQ |
| Mail | Spring Mail. Mailtrap in dev. Log-only sender behind `IEmailSender` if SMTP is not configured. |
| Templates | Thymeleaf |
| Security | JWT resource server. Same signing key or JWKS as the .NET API. Tenant from token for HTTP; tenant from envelope for messages. |
| HTTP reads | `JdbcClient` projections for inbox lists |
| Writes | JPA |
| Tests | JUnit 5, Testcontainers (Postgres + RabbitMQ), WireMock if SMTP is stubbed |
| Build | Gradle Kotlin DSL, Docker multi-stage |

### 13.2 Why Spring Boot is not a toy here

You will implement, and must be able to explain:

- Constructor injection and `@Transactional` on service methods
- Flyway migrations that are never edited after apply
- Hibernate tenant filter, cleared in `finally`
- `@RabbitListener` + manual ack or retry + DLQ
- Idempotency table
- Separate "decide" and "send" steps so SMTP downtime does not block the consumer
- Actuator health

### 13.3 Event envelope

Owned by the .NET side, published from `/Shared/Contracts`. Versioned from day one.

```json
{
  "eventId": "uuid",
  "eventType": "TICKET_ASSIGNED",
  "version": 1,
  "organizationId": "uuid",
  "occurredAt": "2026-12-29T12:34:56Z",
  "correlationId": "string",
  "producer": "hrms-api",
  "payload": {}
}
```

Payloads carry enough denormalised data to render a message without calling back into the monolith.

### 13.4 Release 1 events

| Event | Routing key | Recipients | When it first appears |
|---|---|---|---|
| Password reset requested | `hrms.user.password-reset.v1` | User | Phase 1 thin slice |
| User invited | `hrms.user.invited.v1` | Invited user | Phase 1 |
| Leave submitted | `hrms.leave.submitted.v1` | Reporting manager | Phase 4 |
| Leave approved / rejected | `hrms.leave.decided.v1` | Employee | Phase 4 |
| Ticket created | `hrms.ticket.created.v1` | Desk agents | Phase 6 |
| Ticket assigned | `hrms.ticket.assigned.v1` | Assignee | Phase 6 |
| Ticket status changed | `hrms.ticket.status-changed.v1` | Requester | Phase 6 |
| Ticket commented | `hrms.ticket.commented.v1` | Requester + assignee; internal → agents only | Phase 6 |

### 13.5 Outbox flow

1. The service method updates the business row and calls `IOutboxWriter.AddAsync(evt)` in the same `SaveChangesAsync`.
2. `OutboxPublisher` polls unprocessed rows with `FOR UPDATE SKIP LOCKED`, publishes, stamps `ProcessedAt`.
3. Publish failure increments `AttemptCount` with backoff. Alert after 5 failures.
4. Nightly sweep deletes processed rows older than 7 days.
5. Spring consumer: if `processed_events` already has `eventId`, return. Otherwise set tenant, write PENDING notifications, insert `processed_events`, clear tenant.
6. A `@Scheduled` sweep sends PENDING rows. SMTP failure leaves the row FAILED/PENDING for retry. It does not nack the original business event.

### 13.6 Tenant filter on the JVM

HTTP requests take `organizationId` from the JWT. Message handlers take it from the envelope and reject a message with a missing tenant. Never accept a tenant id from a query string or body.

---

## 14. Testing strategy

| Layer | What | Tool |
|---|---|---|
| Pure rules | Leave overlap, working-day count, ticket transitions, attendance date in org TZ | xUnit / JUnit parameterized tests |
| API + DB | Auth, tenant isolation, unique check-in, outbox row written with the ticket | Testcontainers Postgres |
| Messaging | Publish, consume, duplicate `eventId`, DLQ | Testcontainers RabbitMQ |
| Frontend | Permission hide, login redirect, table empty state | Vitest + RTL + MSW |
| Manual | The numbered walkthrough in each phase exit gate | Browser |

No H2. No mocked Kafka/Rabbit standing in for the broker in integration tests.

Minimum tenant tests before R1:

1. Org A cannot GET Org B employee, ticket, attendance row, or notification.
2. Org A list endpoints never return Org B rows.
3. A refresh token from Org A cannot be used after the user is moved or deactivated.

---

## 15. Local development and production ops

### 15.1 Compose services

`postgres`, `rabbitmq`, `hrms-api`, `notification-service`, `hrms-web`, `mailtrap` or Mailhog, optional `nginx`.

`.env.example` lists every variable. No secrets in git.

### 15.2 Environments

| Env | Purpose |
|---|---|
| Development | Docker Compose, Swagger on, seed data on, log-only or Mailhog email |
| Staging | Same images, real Postgres, real SMTP sandbox |
| Production | HTTPS, secrets from env or Key Vault, Swagger off, seed off |

### 15.3 CI

GitHub Actions:

1. Frontend: `npm ci`, `npx tsc -b --noEmit`, `npx eslint .`, `npm test`, `npm run build`
2. .NET: `dotnet test`
3. Spring: `./gradlew test`
4. Compose smoke: health endpoints

Deploy is a separate workflow after `develop` is green. Do not deploy from a laptop as the normal path.

### 15.4 Observability

- Correlation id from the proxy → .NET logs → outbox → Rabbit header → Spring MDC
- Structured logs
- `/health` on both backends
- Never log tokens or reset URLs

### 15.5 Runbook (write in Phase 7)

`docs/runbook.md`: API down, notification lag, RabbitMQ down, cross-tenant suspicion, failed migration. Also `docs/architecture.md` with the diagram and the decision log from section 4.

---

## 16. Working rules for a solo build

1. One ticket, one branch, one PR into `develop`.
2. Keep PRs reviewable. If a ticket grows past ~400 lines, split it.
3. Migrations are serial. One migration in flight.
4. You write: tenant filter usage, auth rotation, leave rules, attendance date logic, ticket transitions, outbox enlistment, Spring consumer idempotency.
5. AI writes: project scaffolding, Docker, CI, DTO plumbing, TanStack Query hook boilerplate, shadcn wiring, seed scripts, test project setup.
6. Do not commit unless you ask. No AI attribution in commits or PRs.
7. If a phase is late, cut R1.1 scope. Do not cut tenant tests, auth, or the attendance exit gate.

Suggested weekly rhythm while employed: 10–15 focused hours. Phases are sized in effort, not calendar promises.

| Effort | Meaning |
|---|---|
| S | Half day to 1 day |
| M | 2–3 days |
| L | 4–6 days |

---

## 17. Phase plan and tickets

Ticket ids are stable. Use them in branch names: `feature/P0-03-tenant-filter`.

### Phase 0 — Foundation

**Goal:** `docker compose up` serves a tenant-aware health check, and the React shell renders a themed page with `PageHeader` + `DataTable` against MSW.

**Exit gate:** Compose is green. `GET /health` checks Postgres. Frontend lint and typecheck pass. No feature work starts before this.

#### P0-01 Repo hygiene

| Who | Branch | Effort | You learn |
|---|---|---|---|
| AI | `feature/p0-01-repo-hygiene` | S | What belongs in git vs local |

- Finish root `.gitignore`, add `.env.example`, create `develop`, keep README status honest
- Track current `docs/` files. Leave `docs/history/personal/` ignored.
- Remove unused MUI packages

**Review the diff for:** secrets, `node_modules`, `bin/`, `obj/`.

#### P0-02 Backend solution shape

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p0-02-backend-shape` | M | How module registration stays out of `Program.cs` |

- Folders for Employee, module registration convention, `appsettings.json` + Development
- Postgres connection, EF naming, first empty migration
- You: confirm `ITenantScoped` shape and which tables are not tenant-scoped (`Organizations` is the tenant)

#### P0-03 Tenant filter and current user

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p0-03-tenant-filter` | M | Why a missed filter is a data leak |

Skeleton you fill:

```csharp
public interface ITenantScoped
{
    Guid OrganizationId { get; set; }
}

// TODO: in AppDbContext.OnModelCreating, apply HasQueryFilter for every ITenantScoped entity
// TODO: read OrganizationId from ICurrentUser, never from the request
// TODO: on SaveChanges, stamp OrganizationId on insert
// TODO: throw if an existing row's OrganizationId is modified
```

**Pitfalls:** `IgnoreQueryFilters()` left in a query; design-time factory with no current user; filtering `Organizations` itself.

#### P0-04 API envelope, errors, logging, health

| Who | Branch | Effort | You learn |
|---|---|---|---|
| AI | `feature/p0-04-api-crosscut` | M | One error shape for the SPA |

- `ApiResponse<T>`, `PagedResult<T>`, exception handler, FluentValidation, Serilog, correlation id, real health check, CORS for Vite

#### P0-05 Frontend foundation

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p0-05-frontend-foundation` | L | TanStack Query client + feature boundaries |

- Read `DESIGN.md` first. Create `tokens.css` from that spec.
- Vite aliases, AppShell, AuthLayout, Axios instance, `QueryClient`, providers
- `PageHeader`, `DataTable`, `FormField`, `DataState`, `StatusBadge`
- `/design-system` catalog page
- MSW handlers for a fake list
- You: write `queryClient.ts` defaults and the Zustand auth store shape; AI wires shadcn and layout

**Pitfalls:** a second `QueryClient`; cache not cleared on logout; hex colours in a feature file; drifting from `DESIGN.md`.

#### P0-06 Docker, Compose, CI

| Who | Branch | Effort | You learn |
|---|---|---|---|
| AI | `feature/p0-06-compose-ci` | M | One command to boot the stack |

- Dockerfiles, Compose with Postgres + RabbitMQ, GitHub Actions build/test
- Spring Boot empty service with `/actuator/health` so Compose already knows the second runtime

**Phase 0 done when:** Compose up, health checks pass, themed shell renders mocked table, CI file exists.

---

### Phase 1 — Identity

**Goal:** Register an org, log in, refresh, invite a user, see role-aware nav.

**Exit gate:** Two orgs can register. User A cannot list User B's org users. Refresh rotation works. Reused refresh token kills the chain.

#### P1-01 Register, login, JWT

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p1-01-login` | L | Claims, hashing, anonymous vs authenticated |

You write register + login services. AI writes DTOs, validators, controller, TanStack Query mutations, login page.

**Pitfalls:** putting `EmployeeId` in the JWT; returning different errors for unknown email vs bad password (use one message); trusting org id from the body after login.

#### P1-02 Refresh rotation and logout

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p1-02-refresh` | M | Why refresh tokens are hashed and rotated |

**Pitfalls:** storing the raw token; not revoking on reuse; refresh interceptor firing twice and rotating twice.

#### P1-03 Password flows + Spring thin slice

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p1-03-password-notify` | L | Outbox on the first real email |

- Forgot/reset/change password
- Outbox table + writer
- Spring service: Flyway, tenant context, consume `password-reset` and `invited`, Mailhog
- You: token generation, expiry, outbox enlistment, Spring idempotency check
- AI: email templates, Mailhog Compose, reset pages

#### P1-04 Users and roles

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p1-04-users` | L | Permission constants vs role names |

- User CRUD, invite, deactivate, role change
- `/auth/me`, route guards, `usePermission`
- User list UI

#### P1-05 Auth frontend session

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p1-05-session` | M | Refresh mutex and cache reset |

You write the 401 refresh queue and logout cache reset. AI wires pages.

**Phase 1 done when:** the exit gate passes and password reset email appears in Mailhog.

---

### Phase 2 — Organization

**Goal:** Admin can set profile, timezone, departments, designations, locations.

**Exit gate:** Lookup endpoints return only the current org. Delete of a referenced department is blocked.

#### P2-01 Org profile and settings

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p2-01-org-settings` | M | Timezone as data, not as a constant |

#### P2-02 Departments, designations, locations

| Who | Branch | Effort | You learn |
|---|---|---|---|
| AI | `feature/p2-02-org-structure` | L | One CRUD pattern reused three times |

Ship `/lookup` in the same ticket. Later forms depend on it.

**Phase 2 done when:** settings persist, lookups work, tenant tests cover the three lists.

---

### Phase 3 — Employees

**Goal:** HR can manage the directory. Employee can exist without a login.

**Exit gate:** Create employee with no user, link a user, transfer, assign manager, import CSV dry-run.

#### P3-01 Employee CRUD and lifecycle

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p3-01-employees` | L | Employee ≠ User, manager self-ref |

You write create/update/status/transfer/manager rules. AI writes list UI and forms.

**Pitfalls:** requiring a user on create; manager cycle (A reports to B reports to A); unique employee code without `OrganizationId`.

#### P3-02 Link user, lookup, CSV

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p3-02-employee-import` | M | Dry-run vs commit |

**Phase 3 done when:** directory, detail, and lookup work for two orgs without leakage.

---

### Phase 4 — Attendance and leave

**Goal:** First real HRMS demo.

**Exit gate:** Register → employee → check-in → check-out → leave request → manager approve → admin today view shows OnLeave / Present correctly in `Asia/Kolkata`.

#### P4-01 Check-in / check-out

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p4-01-checkin` | L | UTC vs org-local date |

```csharp
public async Task CheckInAsync(CancellationToken ct)
{
    // TODO: resolve EmployeeId from ICurrentEmployeeAccessor; 403 if the user has no employee link
    // TODO: convert UtcNow to Organizations.TimeZone and take the local DateOnly
    // TODO: if approved leave covers today, reject
    // TODO: insert row; unique constraint violation -> 409
    // TODO: set CheckInTime = UtcNow
}
```

**Pitfalls:** using UTC date near midnight IST; allowing check-out without check-in; trusting employee id from the body.

#### P4-02 Leave types and requests

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p4-02-leave` | L | Overlap, balance, approval authority |

You write `LeaveOverlapPolicy` and balance calculation. AI writes forms and tables.

#### P4-03 Admin today view and export

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p4-03-attendance-admin` | M | Projection queries for a dashboard card |

#### P4-04 Leave notifications

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p4-04-leave-events` | M | Event payload without chatty callbacks |

**Phase 4 done when:** the walkthrough passes and Org A cannot read Org B attendance.

---

### Phase 5 — Ticketing MVP

**Goal:** Two desks, ticket lifecycle, comments, history.

**Exit gate:** Employee creates a ticket, agent is assigned, status moves through the legal graph, illegal transition returns 409, history shows every change.

#### P5-01 Desks and categories

| Who | Branch | Effort | You learn |
|---|---|---|---|
| AI | `feature/p5-01-desks` | M | Desk agents as a join table |

#### P5-02 Ticket core and transitions

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p5-02-ticket-workflow` | L | State machine as a pure class |

```csharp
public sealed class TicketTransitionPolicy
{
    public bool CanTransition(TicketStatus from, TicketStatus to, Role role)
    {
        // TODO: encode the allowed graph
        // TODO: reopen only from Resolved
        // TODO: admin may close from any non-closed state
        // TODO: return false rather than throw; the service maps false to 409
    }
}
```

#### P5-03 Comments and history UI

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p5-03-ticket-collab` | M | Internal notes vs public comments |

**Phase 5 done when:** ticket walkthrough passes and `allowed-transitions` drives the buttons.

---

### Phase 6 — Notification completion

**Goal:** Ticket events produce Mailhog email and an in-app inbox row within 5 seconds.

**Exit gate:** Automated test: Org A never receives Org B notifications. Duplicate `eventId` does not create a second inbox row.

#### P6-01 Ticket events and outbox publisher hardening

| Who | Branch | Effort | You learn |
|---|---|---|---|
| You | `feature/p6-01-outbox-publisher` | M | SKIP LOCKED, retry, poison messages |

#### P6-02 Inbox, preferences, templates

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p6-02-inbox` | L | Browser still uses one origin |

- Bell, unread count, inbox page, preference matrix, admin template preview
- TanStack Query notification hooks pointed at the proxied Spring routes

**Phase 6 done when:** assign ticket → email + inbox, tenant test green.

---

### Phase 7 — Production hardening

**Goal:** Public demo that you can walk through without apologising for missing ops.

**Exit gate:** section 21.

#### P7-01 Dashboard and audit

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p7-01-dashboard-audit` | L | CQRS-lite projections |

Dashboard queries are projections. They do not load full ticket graphs.

#### P7-02 Seed, indexes, rate limit, tenant suite

| Who | Branch | Effort | You learn |
|---|---|---|---|
| Split | `feature/p7-02-hardening` | M | Demo data vs production seed flags |

Seed: one demo org, 20 employees, attendance for a week, 30 tickets. Seed runs only in Development.

#### P7-03 Deploy, README, architecture, runbook

| Who | Branch | Effort | You learn |
|---|---|---|---|
| AI | `feature/p7-03-deploy-docs` | M | What you will say when the API is down |

- Deploy API, notification service, SPA, managed Postgres
- `docs/architecture.md`, `docs/runbook.md`
- README matches reality

#### P7-04 Responsive and accessibility pass

| Who | Branch | Effort | You learn |
|---|---|---|---|
| AI | `feature/p7-04-a11y` | M | Sidebar collapse, focus order, labels |

**Phase 7 done when:** a stranger can open the demo URL, log in with seed credentials, and complete the R1 walkthrough.

---

## 18. Release 1.1 and Release 2 (do not pull forward)

**R1.1:** blob attachments, SLA targets, escalation, ticket analytics, saved filters, bulk actions.

**R2 Payroll:** salary components, employee salary assignment, payroll periods, processing, payslips, PF / ESI / PT. Payroll reads employees and attendance. It does not start until Phase 4 data is trusted. Calculation rules live in pure classes with parameterized tests. Never cache payroll results.

**Conditional reporting service:** only if dashboard queries measurably hurt transactional performance. Spring Batch is the candidate then, not now.

---

## 19. Interview talking points

Be able to answer these without reading the code aloud.

1. **Why modular monolith?** One deploy, real module seams, no distributed tenant bugs on day one.
2. **How do you stop Org A reading Org B?** JWT `org_id`, middleware, global query filter, stamped inserts, 404 on cross-tenant ids, automated tests.
3. **Why is Employee not User?** Directory records exist before anyone logs in.
4. **Why TanStack Query?** This UI is almost all server state. Query keys, invalidation, and one refresh path are enough. Zustand holds the session only.
5. **Why not publish to RabbitMQ in the request?** Dual write. Outbox makes the event as durable as the ticket row.
6. **Why is Notification a Spring Boot service?** Async leaf, own data, failure does not roll back a ticket. Also a second runtime you can operate.
7. **Why not extract Employee?** Everything depends on it. Extract leaves first.
8. **How does check-in choose the date?** UTC instant → org IANA timezone → local date. Unique `(org, employee, date)`.
9. **How do ticket transitions work?** Pure policy class, 409 on illegal moves, UI reads `allowed-transitions`.
10. **What would you do next?** R1.1 attachments/SLA, then payroll, reporting service only on a measured trigger.

Resume line, only after R1 is actually deployed:

> Built a multi-tenant HRMS (ASP.NET Core, React, TanStack Query, PostgreSQL) with attendance, leave, and ticketing, plus a Spring Boot notification service using a transactional outbox and RabbitMQ.

Do not claim payroll, AI, or Kubernetes until they exist.

---

## 20. Risks

| Risk | What it looks like | Mitigation |
|---|---|---|
| Scope creep | Payroll or SLA during Phase 2 | Section 4 skip list |
| Tenant leak | Missing filter or `IgnoreQueryFilters` | P0-03 tests before any feature |
| Two-stack fatigue | Spring service unfinished, Compose broken | Thin slice in Phase 1, full inbox in Phase 6 |
| Timezone bugs | Check-in lands on the wrong day | Policy tests with `Asia/Kolkata` near midnight UTC |
| Refresh races | Double refresh rotates twice | Single in-flight mutex |
| Cache bleed | Next login sees previous user | `queryClient.clear()` on logout |
| Solo stall | Phase 0 never ends | Exit gate is Compose + shell, not a perfect design system |

---

## 21. Release 1 exit criteria

- [ ] New org can self-register and log in
- [ ] Refresh rotation and logout work
- [ ] Password reset email arrives in the mail sandbox
- [ ] Departments, designations, locations, employees CRUD
- [ ] Employee can exist without a user, then be linked
- [ ] Check-in / check-out uses org timezone and rejects duplicates
- [ ] Leave request, overlap rejection, manager approve/reject, computed balance
- [ ] Ticket create → assign → legal transitions → comment → close
- [ ] Illegal ticket transition returns 409
- [ ] Ticket assign produces email + in-app notification
- [ ] Dashboard and audit log load
- [ ] Automated test: Org A cannot read Org B employees, attendance, tickets, or notifications
- [ ] `docker compose up` runs web, API, notification, Postgres, RabbitMQ
- [ ] CI runs frontend typecheck/lint/tests, `dotnet test`, Gradle tests
- [ ] Demo is deployed and the README setup steps work on a clean machine
- [ ] You can explain every pattern in section 7 from memory

---

## 22. Progress tracker

### Phase 0
- [x] P0-01 Repo hygiene
- [x] P0-02 Backend solution shape
- [ ] P0-03 Tenant filter and current user
- [ ] P0-04 API envelope, errors, logging, health
- [ ] P0-05 Frontend foundation
- [ ] P0-06 Docker, Compose, CI

### Phase 1
- [ ] P1-01 Register, login, JWT
- [ ] P1-02 Refresh rotation and logout
- [ ] P1-03 Password flows + Spring thin slice
- [ ] P1-04 Users and roles
- [ ] P1-05 Auth frontend session

### Phase 2
- [ ] P2-01 Org profile and settings
- [ ] P2-02 Departments, designations, locations

### Phase 3
- [ ] P3-01 Employee CRUD and lifecycle
- [ ] P3-02 Link user, lookup, CSV

### Phase 4
- [ ] P4-01 Check-in / check-out
- [ ] P4-02 Leave types and requests
- [ ] P4-03 Admin today view and export
- [ ] P4-04 Leave notifications

### Phase 5
- [ ] P5-01 Desks and categories
- [ ] P5-02 Ticket core and transitions
- [ ] P5-03 Comments and history UI

### Phase 6
- [ ] P6-01 Ticket events and outbox publisher hardening
- [ ] P6-02 Inbox, preferences, templates

### Phase 7
- [ ] P7-01 Dashboard and audit
- [ ] P7-02 Seed, indexes, rate limit, tenant suite
- [ ] P7-03 Deploy, README, architecture, runbook
- [ ] P7-04 Responsive and accessibility pass

---

## 23. Next step

Start **P0-01 Repo hygiene**.

```bash
git checkout main
git pull origin main
git checkout -b develop
git push -u origin develop
git checkout -b feature/p0-01-repo-hygiene
```

First concrete step: finish the root `.gitignore`, add `.env.example`, and track the current `docs/` files. Do not scaffold Identity until Phase 0's exit gate is green.

When P0-01 is done, say `what next`.
