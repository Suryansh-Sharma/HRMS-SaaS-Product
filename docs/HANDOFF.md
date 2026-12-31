# HRMS agent handoff

Read this first on a new machine or in a new chat. Then read [HRMS_PRODUCTION_MASTER_PLAN.md](HRMS_PRODUCTION_MASTER_PLAN.md) and [AGENT_INSTRUCTIONS.md](AGENT_INSTRUCTIONS.md).

**Owner:** Suryansh Sharma (solo).  
**Repo:** `https://github.com/Suryansh-Sharma/HRMS-SaaS-Product`  
**Handoff date:** 31 December 2026.  
**Active branch:** `feature/p0-03-tenant-filter`  
**Current ticket:** P0-03 Tenant filter and current user. **Who:** You. The owner writes the core logic.

Ignore any parent-folder `AGENTS.md` that talks about NPS / Electron / SpringEdge. That file is for a different project. This repo follows `docs/AGENT_INSTRUCTIONS.md`. If a user message conflicts with those docs, the user message wins.

---

## 1. What this product is

Multi-tenant HRMS for SMB organisations.

Release 1: identity, organisation structure, employees, attendance and leave, internal ticketing, notifications.

Payroll is Release 2.

This is also a learning project. The owner knows Spring Boot well and is newer to ASP.NET Core. Explain ASP.NET with Spring equivalents. Do not dump large unexplained code. The owner must be able to explain every committed line.

PrepTrack (`https://github.com/Suryansh-Sharma/PrepTrack`) is a separate Spring Boot + Angular project. It is not overshadowed by this repo if both stay focused: PrepTrack = Spring depth and SM-2; HRMS = ASP.NET SaaS, tenancy, and later a real Spring notification service.

---

## 2. How to work with the owner

| Ticket mark | What the agent does |
|---|---|
| **You** | Do not write the solution. Give concepts, a skeleton with `// TODO`, and pitfalls. Review when they say `check`. |
| **AI** | Write boilerplate, wiring, config, docs. Verify. Explain briefly. |
| **Split** | Owner writes core logic. Agent does the rest. |

Trigger phrases:

- `check` — review only, do not edit. Bugs most severe first: file, line, failure scenario, why, small fix snippet.
- `fix it` / `apply fixes` — apply the fixes, then report.
- `done` — move to the next ticket.
- `what next` — next unchecked ticket, branch commands, first step.
- `explain` — short Spring-to-ASP mapping, not a long essay.

Other rules:

- Commit or push only when asked.
- PRs target `develop`, never `main`.
- No AI attribution in commits, PRs, or code.
- Do not commit `HrmsBackend/.idea/**` or other local IDE files.
- Verify with a real build. Report the real result.

---

## 3. Locked stack and architecture

Do not reopen these unless a phase exit gate fails.

| Area | Choice |
|---|---|
| Core API | ASP.NET Core 10 modular monolith, EF Core, PostgreSQL |
| Notifications | Spring Boot later, own DB `hrms_notifications`, RabbitMQ, Flyway |
| Frontend | React 19, Vite, TypeScript, TanStack Query, Zustand, Tailwind, shadcn |
| Design | [DESIGN.md](../DESIGN.md). Light canvas, dark sidebar, primary `#3B6FF5`. Not PrepTrack look. |
| Auth | JWT access token + rotating hashed refresh token. Not built yet. |
| Tenancy | Shared schema, real `OrganizationId` column, resolved on the server |
| Pattern | Controller → Service → `AppDbContext`. No generic repository. |

Folder modules are enough for R1. `Api.csproj` compiles `Shared/**/*.cs` and `Modules/**/*.cs`.

`Organizations` is the tenant. It does **not** implement `ITenantScoped`.

Employee and User are separate tables. An employee can exist without a login.

---

## 4. What is already done

### P0-01 Repo hygiene — done, merged

`.gitignore`, `.env.example`, `develop`, README, MUI removed.

### P0-02 Backend solution shape — done, merged as `#2`

- Module folders and `*Module.cs` registration
- `ModuleRegistration.AddHrmsModules()`
- `AppDbContext`, snake_case naming
- `appsettings.json` + Development
- Empty `InitialCreate` migration
- `ITenantScoped` with `Guid OrganizationId`

### P0-03 — in progress on `feature/p0-03-tenant-filter`

Plumbing is in place. The tenant filter itself is **not** written yet.

Already present:

- `ICurrentUser` in `Shared/Contracts/ICurrentUser.cs` with read-only `OrganizationId`
- `AppDbContext` constructor takes `ICurrentUser`
- `DevCurrentUser` registered in `Program.cs`
- `AppDbContextFactory` passes `DesignTimeCurrentUser`
- Both stubs currently return `Guid.Empty`

Still missing, and this is the owner's work:

1. In `OnModelCreating`, apply `HasQueryFilter` for every `ITenantScoped` entity
2. Read `OrganizationId` from `ICurrentUser`, never from the request
3. On `SaveChanges`, stamp `OrganizationId` on insert
4. Throw if an existing row's `OrganizationId` is modified
5. Do not filter `Organizations`

Until those exist, `currentUser` is unused and the compiler warns `CS9113`.

P0-03 skeleton from the plan:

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

Pitfalls: leftover `IgnoreQueryFilters()`; design-time factory with no current user; filtering `Organizations` itself.

Spring mapping for this ticket:

- `ICurrentUser` ≈ current user from `SecurityContext`
- `HasQueryFilter` ≈ Hibernate tenant filter
- `SaveChanges` stamp ≈ `@PrePersist`
- Fail closed: missing tenant id must not mean "show every row"

There are no tenant-scoped entities yet. The filter still has to be written now so later tables inherit it.

---

## 5. What is not done

- Tenant query filter and SaveChanges rules
- JWT / login
- API envelope, errors, Serilog, real health check
- Frontend foundation
- Docker, Compose, CI
- Spring Boot `notification-service/`
- Any business tables

Current API still only exposes `GET /` and `GET /api/health`.

Local Postgres was previously reachable on `localhost:5432`, but `hrms` / `change-me` failed password auth. Align credentials before `dotnet ef database update`.

`dotnet --version` on the first PC was `11.0.101`. The API targets `net10.0`. Keep EF packages on the 10.x line. Unpinned `dotnet add` previously pulled EF 11 and broke the build.

---

## 6. Next tickets after P0-03

From the master plan, section 22:

1. P0-03 Tenant filter — **You**, current
2. P0-04 API envelope, errors, logging, health — AI
3. P0-05 Frontend foundation — AI
4. P0-06 Docker, Compose, CI — Split
5. Phase 1 starts with register/login/JWT

Do not start P0-04 until P0-03 is checked and done.

---

## 7. New PC setup

```bash
git clone https://github.com/Suryansh-Sharma/HRMS-SaaS-Product.git
cd HRMS-SaaS-Product
git checkout feature/p0-03-tenant-filter
git pull origin feature/p0-03-tenant-filter
```

Need: .NET 10 SDK, Node 20+, PostgreSQL 16+ when applying migrations.

```bash
cd HrmsBackend/src/Api
dotnet restore
dotnet build
dotnet run
```

API: `http://localhost:8080`  
Swagger: `http://localhost:8080/swagger`

VS Code is enough. Required extensions: C# Dev Kit / C#.

Frontend later:

```bash
cd hrms-frontend
npm install
npm run dev
```

---

## 8. Files the next agent should open first

1. This file
2. `docs/AGENT_INSTRUCTIONS.md`
3. `docs/HRMS_PRODUCTION_MASTER_PLAN.md` sections 4, 8, 11, P0-03, and 22
4. `HrmsBackend/src/Shared/Infrastructure/AppDbContext.cs`
5. `HrmsBackend/src/Shared/Contracts/ICurrentUser.cs`
6. `HrmsBackend/src/Shared/Contracts/ITenantScoped.cs`
7. `HrmsBackend/src/Api/Program.cs`
8. `DESIGN.md` before any UI work

---

## 9. First message the owner can paste

```text
Read docs/HANDOFF.md, docs/AGENT_INSTRUCTIONS.md, and the P0-03 ticket in docs/HRMS_PRODUCTION_MASTER_PLAN.md.
I am on feature/p0-03-tenant-filter. P0-03 is a You ticket: guide me, do not write the tenant filter unless I ask.
I am newer to ASP.NET. Explain with Spring equivalents.
Current step: I still need to write HasQueryFilter and SaveChanges rules in AppDbContext.
```
