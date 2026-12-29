# HRMS SaaS — Final Build Plan

**Release 1 target: Ticketing software, live and sellable.**
Team: 2 developers. Stack: ASP.NET Core (modular monolith) + React + PostgreSQL.

---

## 1. Scope Decisions (locked before coding)

These reconcile the two competing roadmaps. Ticketing ships first, but the foundation stays at MVP scope — not the enterprise-grade version.

| Decision | Choice | Why |
|---|---|---|
| RBAC | Role enum + permission **constants** checked via policy | Roles stay simple (Admin / HRAdmin / Manager / Agent / Employee). Permission names exist as constants from day one, so moving to a DB-backed permission table later is a data migration, not a rewrite. |
| Org depth | Departments + Designations + Locations **in scope** | Ticketing needs desks mapped to departments; employee records need designation. Skipping them means a retrofit in week 6. |
| Tenant resolution | Login-based (claim in JWT), subdomain-ready | Subdomain parsing added later as a second `ITenantResolver` implementation. |
| Attendance / Payroll | Deferred — but `ITenantScoped` and the Employee shape are designed to accept them | No structural work now. |
| Attachments / Email | Deferred to Release 1.1 | Biggest scope-creep risk in ticketing. |
| Frontend architecture | Feature-sliced React + shared design system | Set up in Sprint 0 so both devs build against the same primitives from day one. |

---

## 2. Work Split — Two Independent Tracks

The split is **vertical (full-stack per module)**, not backend vs frontend. Each dev owns their module's entities, services, controllers, React feature folder, and tests.

- **Dev A — "Platform & Access"**: Foundation, Tenant, Identity, Users, Roles, Organization, Departments / Designations / Locations
- **Dev B — "People & Work"**: Employee module, Ticketing module (desks, tickets, workflow, comments, history, search)

Dev B is blocked on Dev A for roughly 5 days at the start. Bridge that with **contract-first**: Dev A commits `ITenantScoped`, the `ICurrentUser` accessor, and auth endpoint contracts on Day 2, so Dev B codes against stubs and MSW mocks.

The only shared files are `Program.cs`, `AppDbContext`, `/Shared/*` (backend) and `/src/shared/*` + the design tokens (frontend). All are frozen after Sprint 0.

---

## 3. Backend Folder Structure

```
/src
  /Api                      -> Web API host (Program.cs, middleware pipeline, routing)
  /Modules
    /Identity               -> auth, users, roles, org membership       [Dev A]
    /Organization           -> org profile, departments, designations,
                               locations, settings                      [Dev A]
    /Employee               -> employee lifecycle, user linkage         [Dev B]
    /Ticketing              -> desks, tickets, workflow, comments       [Dev B]
    /Attendance             -> (later)
    /Payroll                -> (later)
  /Shared
    /Infrastructure         -> AppDbContext, tenant resolution, EF
                               migrations, logging, audit
    /Contracts              -> minimal cross-module DTOs / interfaces
```

Inside each module, keep it flat and pragmatic:

```
/Ticketing
  /Controllers              -> API endpoints
  /Services                 -> business logic (status transitions, assignment rules)
  /Entities                 -> EF Core entities for this module
  /Dtos                     -> request/response models
  TicketingModule.cs        -> registers this module's services/routes with DI
```

Pattern: **Controller → Service → EF Core DbContext → Postgres.** No CQRS, no repository wrapper. Ticketing and employee data are CRUD-plus-business-rules, not the wildly-divergent read/write shapes CQRS is designed for.

**Multi-tenancy, enforced structurally:**
- One shared `AppDbContext` with a global query filter applied centrally to every entity implementing `ITenantScoped`
- Every module's entities implement `ITenantScoped` — tenant scoping is structural, not something to remember
- Tenant resolution happens in one middleware in `/Shared/Infrastructure`, never duplicated per module
- `OrganizationId` sits directly on every tenant-scoped table, never inferred through joins
- **Never** trust a tenant ID from the client — always resolve server-side from the authenticated token

---

## 4. Frontend Architecture (React)

### 4.1 Stack

| Concern | Choice | Notes |
|---|---|---|
| Build tool | **Vite** | Fast dev server, simple config, first-class TS |
| Language | **TypeScript, strict mode** | API DTOs typed once, shared across features |
| Routing | **React Router v6** (data routers) | Nested layouts map cleanly to the app shell |
| Server state | **TanStack Query** | Caching, refetch, pagination, optimistic updates — removes most `useEffect` data-fetching code |
| Client state | **Zustand** (auth/session only) | Everything else is server state; no Redux |
| Forms | **React Hook Form + Zod** | Zod schemas mirror backend FluentValidation rules |
| HTTP | **Axios** instance + interceptors | Attaches access token, handles 401 → refresh → retry |
| Styling | **Tailwind CSS + CSS custom properties** | Tokens in CSS vars, utilities in Tailwind — see §5 |
| Components | **shadcn/ui** (Radix primitives, owned in-repo) | Accessible, unstyled base; we theme it with our tokens |
| Icons | **lucide-react** | One icon set, consistent stroke weight |
| Tables | **TanStack Table** | Every list screen (employees, tickets, users) uses one table shell |
| Dates | **date-fns** | Formatting respects org timezone setting |
| Notifications | **sonner** | One toast system, used everywhere |
| Testing | **Vitest + React Testing Library + MSW** | MSW mocks unblock Dev B during Sprint 0–1 |

### 4.2 Folder Structure

Mirror the backend's feature thinking rather than the classic `/components`, `/pages`, `/services` split that gets messy fast:

```
/src
  /app
    router.tsx              -> route tree, lazy-loaded features
    providers.tsx           -> QueryClient, Theme, Toaster, ErrorBoundary
    /layouts
      AppShell.tsx          -> sidebar + topbar + content outlet
      AuthLayout.tsx        -> centered card for login/reset screens
  /features
    /auth                   [Dev A]
    /users                  [Dev A]
    /organization           [Dev A]  (profile, departments, designations, locations, settings)
    /employees              [Dev B]
    /tickets                [Dev B]
    /desks                  [Dev B]
    /dashboard              [Dev A]
  /shared
    /components             -> truly reusable UI (see §5.4)
    /ui                     -> shadcn primitives (button, input, dialog, select...)
    /api                    -> axios instance, interceptors, error normaliser
    /hooks                  -> usePagination, useDebounce, usePermission, useOrgSettings
    /lib                    -> formatters, date helpers, cn()
    /types                  -> shared DTOs, ApiResponse<T>, PagedResult<T>
    /constants              -> permissions, ticket statuses, route paths
  /styles
    tokens.css              -> design tokens (single source of truth)
    globals.css             -> resets, base typography, Tailwind layers
```

Each feature folder is self-contained:

```
/features/tickets
  /api                      -> useTickets(), useTicket(id), useCreateTicket() — TanStack Query hooks
  /components               -> TicketTable, TicketStatusBadge, TicketTimeline, AssignAgentDialog
  /pages                    -> TicketListPage, TicketDetailPage, CreateTicketPage
  /schemas                  -> Zod schemas for ticket forms
  /types                    -> Ticket, TicketComment, TicketHistoryEntry
  index.ts                  -> public surface of this feature
```

**Rule: features never import from each other.** If `/tickets` needs an employee picker, that picker lives in `/shared/components` and reads from a `/lookup` endpoint. This is what keeps the two devs out of each other's files.

### 4.3 Cross-cutting frontend concerns (built in Sprint 0)

- **Auth interceptor** — 401 triggers a single in-flight refresh call; queued requests retry after it resolves; a second failure clears session and redirects to login
- **Route guards** — `<RequireAuth>` and `<RequirePermission permission={PERMISSIONS.TICKET_ASSIGN}>` wrappers; the permission list comes from `GET /auth/me`
- **`usePermission()` hook** — hides buttons the user can't use. UI hiding is convenience only; the API is the real gate
- **Error normaliser** — backend `ApiResponse<T>` errors map to a single shape, surfaced as toasts (transient) or inline field errors (validation)
- **List-screen contract** — every list page uses the same URL-synced state: `?page=&pageSize=&sort=&q=&filter…`, so filters survive refresh and are shareable
- **Empty / loading / error states** — one `<DataState>` wrapper so no dev hand-rolls a spinner

---

## 5. Design System — "Look Identical Everywhere"

This is set up in Sprint 0, before feature work. Both devs consume it; neither writes raw colour values or font sizes in a feature folder.

### 5.1 Typography

**One family: `Inter`** — self-hosted via `@fontsource-variable/inter` (no Google Fonts CDN dependency, no layout shift, works offline in enterprise networks).
**Numeric data: `Inter` with `font-variant-numeric: tabular-nums`** so ticket counts, dates, and IDs align in table columns.
**Code / ticket IDs: `JetBrains Mono`**, used only for ticket numbers and audit payloads.

| Token | Size / Line height | Weight | Used for |
|---|---|---|---|
| `--text-display` | 30px / 36px | 600 | Page hero (dashboard only) |
| `--text-h1` | 24px / 32px | 600 | Page titles |
| `--text-h2` | 20px / 28px | 600 | Section headers, dialog titles |
| `--text-h3` | 16px / 24px | 600 | Card headers |
| `--text-body` | 14px / 20px | 400 | **Default** — tables, forms, everything |
| `--text-body-strong` | 14px / 20px | 500 | Emphasised cells, labels |
| `--text-small` | 13px / 18px | 400 | Helper text, timestamps |
| `--text-caption` | 12px / 16px | 500 | Badges, table headers (uppercase, `0.04em` tracking) |

14px body is deliberate — this is a dense data application, not a marketing site.

### 5.2 Colour Tokens

Defined once in `tokens.css` as CSS custom properties, consumed through Tailwind's theme config. Dark mode is a token override, not a second stylesheet.

```css
:root {
  /* Brand */
  --color-primary:            #2563EB;   /* actions, links, active nav */
  --color-primary-hover:      #1D4ED8;
  --color-primary-subtle:     #EFF6FF;   /* selected rows, badge backgrounds */

  /* Neutrals */
  --color-bg:                 #F8FAFC;   /* app canvas */
  --color-surface:            #FFFFFF;   /* cards, tables, dialogs */
  --color-surface-subtle:     #F1F5F9;   /* table header, hover row */
  --color-border:             #E2E8F0;
  --color-border-strong:      #CBD5E1;   /* input borders */
  --color-text:               #0F172A;   /* primary text */
  --color-text-muted:         #64748B;   /* secondary, helper */
  --color-text-disabled:      #94A3B8;

  /* Semantic */
  --color-success:            #16A34A;
  --color-warning:            #D97706;
  --color-danger:             #DC2626;
  --color-info:               #0891B2;
  /* each has a -subtle variant for badge backgrounds */

  /* Ticket status (fixed, never re-picked per screen) */
  --status-open:              #0891B2;
  --status-in-progress:       #2563EB;
  --status-waiting:           #D97706;
  --status-resolved:          #16A34A;
  --status-closed:            #64748B;

  /* Priority */
  --priority-low:             #64748B;
  --priority-medium:          #0891B2;
  --priority-high:            #D97706;
  --priority-urgent:          #DC2626;
}
```

Status and priority colours live in tokens because they appear in the table, the detail header, the dashboard chart, and the timeline — four places, two developers. One source prevents drift.

### 5.3 Spacing, Radius, Elevation

- **Spacing scale: 4px base** — `4, 8, 12, 16, 24, 32, 48, 64`. Nothing off-scale.
- **Radius**: `--radius-sm: 4px` (badges, inputs), `--radius-md: 8px` (cards, dialogs), `--radius-full` (avatars, pills)
- **Elevation**: only three shadows — `--shadow-card`, `--shadow-dropdown`, `--shadow-dialog`. No custom shadows in feature code.
- **Layout constants**: sidebar `256px` (collapsed `64px`), topbar `56px`, content max-width `1440px`, page padding `24px`
- **Focus ring**: `2px solid var(--color-primary)` with `2px` offset — applied globally, never removed

### 5.4 Shared Component Contract

Built in Sprint 0 and Sprint 4; these are the only components allowed to define their own visual styling.

| Component | Responsibility |
|---|---|
| `<PageHeader>` | Title, breadcrumb, description, right-aligned action slot — **every** page uses it |
| `<DataTable>` | TanStack Table shell: sorting, pagination, column visibility, row selection, sticky header, empty state |
| `<FilterBar>` | Search input + filter chips, syncs to URL params |
| `<StatusBadge>` | Reads from status/priority tokens — takes a status, never a colour |
| `<FormField>` | Label + control + helper + error, wired to React Hook Form |
| `<ConfirmDialog>` | Destructive actions — one dialog, one copy pattern |
| `<EntityDrawer>` | Right-side detail panel (employee, ticket quick view) |
| `<DataState>` | Loading skeleton / empty / error, one component |
| `<Timeline>` | Ticket history and audit trails |
| `<UserAvatar>` | Initials fallback, consistent sizing |
| `<EmptyState>` | Illustration slot + title + description + primary action |

**Enforcement:** an ESLint rule bans hex colours and raw `px` font sizes inside `/features/**`. If a dev needs something new, it goes into `/shared` via its own small PR — reviewed by the other dev. That review is the design-consistency gate.

### 5.5 Interaction Consistency Rules

1. Primary action is always **top-right** of the page header; destructive actions are never primary-coloured
2. All lists default to `pageSize=25`, sorted newest-first
3. Every mutation shows a toast: success (green, 3s) or error (red, persistent with retry)
4. Forms disable submit while pending and show an inline spinner in the button — never a full-page overlay
5. Dates render via `formatDate()` using the org's timezone setting — no raw `toLocaleString()` anywhere
6. All dialogs are Radix-based, Esc-closable, focus-trapped
7. Skeletons match the shape of the content they replace (table skeleton for tables, card skeleton for cards)

---

## 6. Sprint Plan

### Sprint 0 — Foundation (Week 1, joint, ~4 days)

Both devs pair on this. It's the only shared-file work in the project; do it together so there's no merge war later.

**Backend**

| Item | Owner |
|---|---|
| Solution scaffold, `/Modules`, `/Shared`, module registration convention | A |
| `AppDbContext`, Postgres, EF migration strategy, naming conventions | A |
| `ITenantScoped`, global query filter, `TenantResolutionMiddleware`, `ICurrentUser` | A |
| `ApiResponse<T>`, `PagedResult<T>`, global exception handler, FluentValidation pipeline | B |
| Serilog + correlation ID, `/health`, appsettings per environment | B |
| Dockerfiles (API + web), docker-compose (api / web / postgres) | A |
| GitHub Actions: build → test → migrate → deploy to Azure App Service | A |

**Frontend**

| Item | Owner |
|---|---|
| Vite + TS + Tailwind scaffold, path aliases, strict lint config | B |
| `tokens.css` + Tailwind theme mapping, Inter self-hosted, dark-mode overrides | B |
| `AppShell` (sidebar, topbar, breadcrumb) + `AuthLayout` | A |
| Axios instance, auth interceptor with refresh queue, error normaliser | A |
| `QueryClient` config (stale times, retry policy), providers tree | A |
| `PageHeader`, `DataTable`, `FormField`, `DataState`, `StatusBadge` | B |
| MSW mock handlers for auth + one list endpoint (unblocks Dev B) | A |
| ESLint rule banning hex colours / raw font sizes in `/features` | B |

**Exit gate:** `docker compose up` serves a tenant-scoped "ping" endpoint, and the React shell renders a themed page using `PageHeader` + `DataTable` against mocked data. Nobody moves on until this is green.

---

### Sprint 1 — Tenant + Identity (Week 2–3) · Dev A

**`/Modules/Identity`**

```
POST   /api/v1/auth/register-organization   -> creates Org + first Admin user (public, rate-limited)
POST   /api/v1/auth/login                   -> access + refresh token
POST   /api/v1/auth/refresh                 -> rotate refresh token
POST   /api/v1/auth/logout                  -> revoke refresh token
POST   /api/v1/auth/forgot-password
POST   /api/v1/auth/reset-password
POST   /api/v1/auth/change-password
GET    /api/v1/auth/me                      -> user + org + role + permissions

GET    /api/v1/users                        -> paged; filter: role, isActive, q
POST   /api/v1/users                        -> invite / create user
GET    /api/v1/users/{id}
PUT    /api/v1/users/{id}
PATCH  /api/v1/users/{id}/status            -> activate / deactivate
PATCH  /api/v1/users/{id}/role
POST   /api/v1/users/{id}/resend-invite
DELETE /api/v1/users/{id}                   -> soft delete

GET    /api/v1/roles                        -> static list + permission map (read-only in R1)
GET    /api/v1/permissions                  -> constants catalogue
```

**Tables:** `Organizations`, `Users`, `RefreshTokens` (hashed, rotating, `ReplacedByTokenId`).

**Frontend — `/features/auth`, `/features/users`:** login, register organisation, forgot/reset password, change password, guarded app shell with role-aware navigation, user list (`DataTable`), invite user dialog, role change dialog.

---

### Sprint 2 — Organization Management (Week 3–4) · Dev A

**`/Modules/Organization`**

```
GET    /api/v1/organization                 -> current org profile
PUT    /api/v1/organization
GET    /api/v1/organization/settings        -> timezone, date format, working days, fiscal start
PUT    /api/v1/organization/settings

GET    /api/v1/departments                  -> paged + q
POST   /api/v1/departments
GET    /api/v1/departments/{id}
PUT    /api/v1/departments/{id}
DELETE /api/v1/departments/{id}             -> blocked if referenced
GET    /api/v1/departments/lookup           -> id + name only, for dropdowns

GET    /api/v1/designations                 (same 6 verbs + /lookup)
GET    /api/v1/locations                    (same 6 verbs + /lookup)
```

The `/lookup` endpoints matter — they are Dev B's dependency for employee forms and desk mapping. Ship them early.

**Frontend — `/features/organization`:** settings page (tabbed: Profile / Preferences), three near-identical CRUD screens built from the same `DataTable` + `EntityDrawer` pattern. Because the shared components already exist, these are fast.

---

### Sprint 2 (parallel) — Employee Management (Week 3–4) · Dev B

**`/Modules/Employee`**

```
GET    /api/v1/employees                    -> paged; filter: departmentId, designationId,
                                               locationId, status, managerId, q
POST   /api/v1/employees
GET    /api/v1/employees/{id}
PUT    /api/v1/employees/{id}
PATCH  /api/v1/employees/{id}/status        -> activate / deactivate
POST   /api/v1/employees/{id}/link-user     -> attach existing / new User account
DELETE /api/v1/employees/{id}/link-user
PATCH  /api/v1/employees/{id}/transfer      -> department / designation / location
PATCH  /api/v1/employees/{id}/reporting-manager
GET    /api/v1/employees/{id}/direct-reports
GET    /api/v1/employees/lookup             -> id + code + name, for requester/agent pickers
GET    /api/v1/employees/export             -> CSV
POST   /api/v1/employees/import             -> CSV, dry-run + commit
```

**Tables:** `Employees` with `OrganizationId`, nullable `UserId`, `EmployeeCode` (unique per org), `DepartmentId`, `DesignationId`, `LocationId`, `ReportingManagerId` (self-ref), `EmploymentType`, `Status`, nullable `ExitDate`. Employee ≠ User stays intact — an employee can exist with no login.

**Frontend — `/features/employees`:** list with multi-filter `FilterBar`, multi-step create form (Personal → Employment → Access), detail page with tabs, transfer dialog, CSV import with dry-run preview table, `<EmployeePicker>` contributed to `/shared/components`.

---

### Sprint 3 — Ticketing MVP Core (Week 5–6) · Dev B

**`/Modules/Ticketing`**

```
GET    /api/v1/desks                        -> support desks (IT, HR, Finance, custom)
POST   /api/v1/desks
GET    /api/v1/desks/{id}
PUT    /api/v1/desks/{id}
DELETE /api/v1/desks/{id}
GET    /api/v1/desks/{id}/agents
POST   /api/v1/desks/{id}/agents            -> assign employee as agent
DELETE /api/v1/desks/{id}/agents/{employeeId}

GET    /api/v1/ticket-categories            -> scoped to desk: ?deskId=
POST   /api/v1/ticket-categories
PUT    /api/v1/ticket-categories/{id}
DELETE /api/v1/ticket-categories/{id}

POST   /api/v1/tickets                      -> auto ticket number TKT-{org}-{seq}
GET    /api/v1/tickets                      -> paged; filter: status, priority, deskId,
                                               categoryId, assigneeId, requesterId,
                                               createdFrom / createdTo, q (subject + description)
GET    /api/v1/tickets/my                   -> raised by me
GET    /api/v1/tickets/assigned-to-me
GET    /api/v1/tickets/{id}
PUT    /api/v1/tickets/{id}                 -> subject, description, category
PATCH  /api/v1/tickets/{id}/status          -> validated transition
PATCH  /api/v1/tickets/{id}/priority
PATCH  /api/v1/tickets/{id}/assign          -> agent or unassign
PATCH  /api/v1/tickets/{id}/desk            -> transfer between desks
GET    /api/v1/tickets/{id}/history         -> audit trail
GET    /api/v1/tickets/{id}/allowed-transitions
```

**Workflow:** `OPEN → IN_PROGRESS → WAITING → RESOLVED → CLOSED`, plus `RESOLVED → OPEN` (reopen) and `* → CLOSED` for admins. Enforce in a `TicketStatusPolicy` class, not in the controller — that's the seam where SLA and escalation plug in later.

**Tables:** `SupportDesks`, `DeskAgents`, `TicketCategories`, `Tickets`, `TicketComments`, `TicketHistory` — all `ITenantScoped`.

**Frontend — `/features/tickets`, `/features/desks`:** ticket list with saved-view tabs (All / My / Assigned to me), create form with desk → category cascade, detail page (header with `StatusBadge` + priority, description, `Timeline` for history), assign dialog using `<EmployeePicker>`, desk configuration screens. `allowed-transitions` drives which status buttons render — the UI never hardcodes the workflow.

---

### Sprint 4 — Collaboration + Polish (Week 7–8) · both

**Dev B — comments & visibility**

```
GET    /api/v1/tickets/{id}/comments        -> ?includeInternal= (agents only)
POST   /api/v1/tickets/{id}/comments        -> isInternal flag
PUT    /api/v1/tickets/{id}/comments/{cid}
DELETE /api/v1/tickets/{id}/comments/{cid}
```

Frontend: comment thread merged into the ticket `Timeline`, internal notes visually distinct (amber left border, "Internal" caption badge), edit/delete with `ConfirmDialog`.

**Dev A — dashboard, audit, hardening**

```
GET    /api/v1/dashboard/summary            -> open / in-progress / resolved counts, by priority
GET    /api/v1/dashboard/tickets-by-desk
GET    /api/v1/dashboard/recent-activity
GET    /api/v1/audit-logs                   -> paged; filter: entityType, entityId, userId, date
```

Plus: rate limiting, CORS lockdown, seed script (demo org + 20 employees + 30 tickets), Postgres indexes on every `(OrganizationId, <filter column>)` pair, cross-tenant leak test suite.

Frontend: dashboard with stat cards and a status-token-coloured chart (Recharts, colours pulled from CSS vars), audit log table, responsive pass (sidebar collapses under 1024px, tables become stacked cards under 768px), accessibility pass (focus order, labels, contrast).

**Release 1 exit criteria:** a new org can self-register, add departments and employees, configure two desks, and run a ticket end-to-end — with an automated test proving Org A cannot read Org B's tickets.

---

## 7. Release 1.1 Backlog (do not pull into R1)

Attachments (blob storage) · email notifications · SLA targets & escalation · ticket analytics · saved filters · bulk actions.
Then Attendance (Sprint 9–10), then Payroll.

---

## 8. Coordination Rules for Two Devs

1. **Branch per module**: `feat/identity/*`, `feat/ticketing/*`. Never both in one PR.
2. **Migrations are serialised** — one dev at a time, announce before generating. Two concurrent EF migrations on a shared `AppDbContext` is the fastest way to lose a day.
3. **Contract PRs first** — any cross-module DTO or shared React component goes into `/Shared/Contracts` or `/src/shared` as its own small PR, merged before the consuming work starts.
4. **Shared-component PRs are the design gate** — the other dev reviews for token compliance, not just correctness.
5. **Cross-review everything** — cheapest learning mechanism available on a 2-person team.
6. **Weekly 30-min sync** — what merged, what's blocked, any shared-file change.

---

## 9. Estimated Timeline

| Week | Dev A | Dev B |
|---|---|---|
| 1 | Sprint 0 — foundation (joint) | Sprint 0 — foundation (joint) |
| 2–3 | Identity + Users | Employee module (against mocks, then real) |
| 3–4 | Organization + lookups | Employee module (cont.) |
| 5–6 | Buffer, review, infra hardening | Ticketing MVP core |
| 7–8 | Dashboard, audit, polish | Comments, ticket polish |

**Target: client-ready ticketing release at end of Week 8.**
