# HRMS SaaS Product

Multi-tenant HRMS for SMB organisations. Release 1 covers identity, organisation structure, employees, attendance and leave, internal ticketing, and notifications.

**Current status:** Phase 0 in progress. P0-01 is done. The backend has module folders, `AppDbContext`, snake_case EF naming, and an empty `InitialCreate` migration. Auth, tenant filter, Docker, and CI are not implemented yet. The frontend is still the Vite React starter.

**Build plan:** [docs/HRMS_PRODUCTION_MASTER_PLAN.md](docs/HRMS_PRODUCTION_MASTER_PLAN.md) is the source of truth. Older roadmaps live in [docs/history/](docs/history/).

**New chat / new PC:** start with [docs/HANDOFF.md](docs/HANDOFF.md).

**Design:** [DESIGN.md](DESIGN.md) is the visual source of truth. Read it before any UI work.

## Goal

Ship a production-shaped demo that a new organisation can use end to end:

1. Self-register and log in
2. Set up departments, designations, and locations
3. Manage employees
4. Check in / check out and run leave approval
5. Raise and resolve tickets
6. Receive email and in-app notifications

Payroll is Release 2.

## Target stack

| Layer | Choice |
|---|---|
| Frontend | React 19, Vite, TypeScript, TanStack Query, Zustand, Tailwind CSS, shadcn/ui |
| Design | [DESIGN.md](DESIGN.md): light canvas, dark sidebar, one primary blue |
| Core API | ASP.NET Core 10 modular monolith, EF Core, PostgreSQL |
| Notifications | Spring Boot, own PostgreSQL database, RabbitMQ, Flyway |
| Auth | JWT access token + rotating hashed refresh token |
| Tenancy | Shared schema, `OrganizationId` on every tenant table, resolved from the JWT |
| Local ops | Docker Compose |
| CI | GitHub Actions |

ASP.NET Core owns transactional HR data. Spring Boot owns notification delivery. The browser talks to one origin.

## Architecture

```text
React (TanStack Query)
    -> reverse proxy (one origin)
        -> ASP.NET Core API  -> PostgreSQL hrms
        -> outbox            -> RabbitMQ -> Spring Boot notification service
                                            -> PostgreSQL hrms_notifications
```

Tenant isolation is enforced on the server. The client never supplies a trusted organisation id.

## Repository layout

```text
HRMS-SaaS-Product/
├── DESIGN.md                      Visual design system
├── hrms-frontend/                 React / Vite app (starter today)
├── HrmsBackend/                   ASP.NET Core solution
│   ├── src/Api/                   Host, `AppDbContext` registration, migrations
│   ├── src/Modules/               Identity, Organization, Employee, Attendance, Ticketing, Payroll
│   └── src/Shared/                Contracts and infrastructure
├── docs/
│   ├── HRMS_PRODUCTION_MASTER_PLAN.md
│   ├── AGENT_INSTRUCTIONS.md
│   └── history/                   Superseded plans
└── README.md
```

`notification-service/`, Compose files, and tests are created in Phase 0. See the master plan.

## Data model (Release 1)

Core tables: Organizations, Users, RefreshTokens, Departments, Designations, Locations, Employees, AttendanceRecords, LeaveTypes, LeaveRequests, SupportDesks, Tickets, TicketComments, TicketHistory, AuditLogs, OutboxMessages.

Employee and User are separate. An employee can exist without a login.

Full schema: [docs/HRMS_PRODUCTION_MASTER_PLAN.md](docs/HRMS_PRODUCTION_MASTER_PLAN.md) section 9.

## API

Release 1 base path: `/api/v1`. Endpoint list: master plan section 10.

Today the running API only exposes:

- `GET /`
- `GET /api/health`

Swagger in Development: `http://localhost:8080/swagger`.

## Roadmap

- [ ] Phase 0 — Foundation
- [ ] Phase 1 — Identity
- [ ] Phase 2 — Organization
- [ ] Phase 3 — Employees
- [ ] Phase 4 — Attendance and leave
- [ ] Phase 5 — Ticketing MVP
- [ ] Phase 6 — Notifications
- [ ] Phase 7 — Dashboard, audit, deploy
- [ ] Release 1.1 — Attachments, SLA, analytics
- [ ] Release 2 — Payroll

Ticket-level checkboxes live in the master plan, section 22.

## Testing

When the test projects exist:

- Unit tests for leave overlap, attendance dates, and ticket transitions
- Integration tests with Testcontainers for auth, tenant isolation, and messaging
- Frontend tests with Vitest, React Testing Library, and MSW
- A required suite proving Org A cannot read Org B data

## Local setup (today)

### Prerequisites

- Node.js 20+
- .NET 10 SDK
- PostgreSQL 16+ (needed once you apply migrations; the API currently starts without querying it)

### Frontend

```bash
cd hrms-frontend
npm install
npm run dev
```

Vite serves the starter app, usually at `http://localhost:5173`.

### Backend

```bash
cd HrmsBackend/src/Api
dotnet restore
dotnet run
```

The API listens on `http://localhost:8080`. Swagger is at `/swagger`.

Development connection string lives in `HrmsBackend/src/Api/appsettings.Development.json`. Match it to your local Postgres user, or override `ConnectionStrings__Hrms`.

Docker Compose and the Spring Boot service are still Phase 0 work. Do not expect them until that phase is done.

## Branching

```text
feature/<ticket>-<name>  ->  develop  ->  main
```

Open pull requests into `develop`. Do not open feature PRs straight into `main`.

Commit only when asked. Use conventional messages, for example `feat(identity): add refresh token rotation`.

## Design philosophy

- Finish a phase before starting the next. A working small system beats a half-built large one.
- Keep module boundaries real so a later extraction is a lift, not a rewrite.
- Enforce tenant scope in the data layer, not in the UI.
- Put workflow rules in pure policy classes that can be unit-tested.
- Use TanStack Query for server state. Keep Zustand for auth/session only.
- Follow [DESIGN.md](DESIGN.md) on every screen. Shared components own the look.
- Extract Notification first. Leave Employee and Identity in the monolith.

## License

Proprietary and confidential.
