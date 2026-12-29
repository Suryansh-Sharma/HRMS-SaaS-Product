# HRMS SaaS — Evolution Path

**Companion to `hrms-final-plan.md`.** Covers what happens *after* Release 1 ships: the first Spring Boot service, the outbox implementation on the .NET side, and the conditions under which further extraction is justified.

**Nothing in this document is on the Release 1 critical path.** If Release 1 is late, this document waits.

---

## 1. Guiding Principle

> Extract leaves, not roots. Extract when something forces you to, not on a date.

The modular monolith is not a compromise to be corrected — it is the standard on-ramp. Three properties of the Release 1 build already make future extraction cheap, and the only real obligation between now and then is **not breaking them**:

1. **Module boundaries are real** — each `/Modules/*` folder owns its entities, services, controllers, and DI registration. Extracting a module means lifting a folder, not untangling a codebase.
2. **`OrganizationId` sits directly on every tenant-scoped table**, never inferred through joins. When a table moves to another database it carries its tenant scope with it. This is the single biggest factor in whether multi-tenant extraction is survivable.
3. **Frontend is feature-sliced** — `/features/tickets` calls `/api/v1/tickets`. If that route later points at a gateway proxying to a Spring Boot service, the React code does not change.

### Rules to protect those properties

- No cross-module foreign keys. A module references another module's data by ID only, resolved through `/Shared/Contracts`.
- No module reads another module's tables directly. Go through the owning module's service.
- `/Shared/Contracts` stays minimal — DTOs and interfaces only, never business logic.
- Every new table implements `ITenantScoped` with `OrganizationId` as a real column.
- No shared mutable state between modules beyond `AppDbContext`.

These cost nothing during Release 1 and are the entire preparation required.

---

## 2. Extraction Ranking

Not every module is equally extractable. Ranked by how cleanly it could leave the monolith:

| Candidate | Extractability | Reasoning |
|---|---|---|
| **Notification** | Easiest | Doesn't exist yet. Async by nature, owns its own data, nothing holds a foreign key into it, failure is non-fatal. Build it *as* a service. |
| **Reporting / Analytics** | Easy | Read-only. Can consume a read replica or an event stream. No write coordination. |
| **File / Document** | Easy | Blob storage plus metadata. Naturally isolated. |
| **Ticketing** | Medium | Self-contained workflow, but reads Employee and Desk data constantly. Needs an employee cache or chatty sync calls. |
| **Payroll** | Medium-hard | Strong isolation case (compliance, audit), but reads employee + attendance heavily and must be transactionally correct. |
| **Employee** | Hard | Everything depends on it. It is the shared foundation — should be the *last* thing to leave, if ever. |
| **Identity** | Hard-ish | Extractable, but auth is the one place a network hop hurts most. Prefer buying (Keycloak, Auth0, Entra ID) over build-then-extract. |

**Notification and Reporting are leaves. Employee is the root.** Start at the leaves.

---

## 3. The Honest Cost of Polyglot Microservices

Stated plainly so the decision is made with eyes open. For a 2-person team:

- Two runtimes, two dependency ecosystems, two CI pipelines, two sets of security patches
- Distributed tracing across .NET and JVM — doable via OpenTelemetry, but it is work you will be doing at 2am during an incident
- **Tenant resolution implemented twice, correctly, in two languages.** A bug in one is a cross-tenant data leak
- Local development now requires running two stacks
- **Bus factor per language is one.** Neither developer can quickly cover the other's service

Microservices cost more than a monolith. Polyglot microservices cost roughly double that again. The Notification service is worth that cost because it is genuinely better as a separate async service — not because the architecture feels more correct.

**Forcing functions that justify further extraction:**

- A module with genuinely different scaling characteristics (e.g. reporting hammering the DB and degrading transactional workloads)
- A compliance or contractual requirement for data isolation from a specific client
- A third and fourth developer creating real merge contention
- A module whose deploy cadence must differ sharply from the rest

**Not forcing functions:** the architecture feeling cleaner, wanting to learn a technology, a blog post, a conference talk.

---

## 4. Phase A — Notification Service (Spring Boot)

**Timing:** starts after Release 1 ships. ~3 weeks part-time.
**Owner:** Dev B (holds the ticketing domain), reviewed by Dev A.
**Risk:** low — if it stalls, disable the consumer and the product still works.

### 4.1 Why this one

Notifications are genuinely asynchronous, genuinely low-risk (a failed email does not corrupt a ticket), and have a clean contract boundary. It is the correct architecture regardless of whether anything else is ever extracted — which is exactly what makes it a safe place to learn Spring.

### 4.2 Stack

| Concern | Choice |
|---|---|
| Framework | Spring Boot 3.x (Java 21) |
| Persistence | Spring Data JPA + PostgreSQL (own database) |
| Migrations | Flyway |
| Messaging | Spring AMQP + RabbitMQ |
| Templating | Thymeleaf (email bodies) |
| Mail | Spring Mail → SMTP (Mailtrap in dev, SES/SendGrid in prod) |
| Security | Spring Security, service-to-service via shared-secret JWT |
| Scheduling | Spring `@Scheduled` (digest emails, retry sweeps) |
| Observability | Micrometer + OpenTelemetry → same collector as the .NET API |
| Testing | JUnit 5, Testcontainers (Postgres + RabbitMQ), WireMock |
| Build | Gradle (Kotlin DSL), Docker multi-stage |

### 4.3 Own database, own schema

The service owns `hrms_notifications` — a **separate database**, not a separate schema in the shared one. Sharing a database is the most common way a "microservice" quietly stays coupled.

```
notification_templates
  id                  uuid, PK
  organization_id     uuid, nullable        -- null = platform default template
  event_type          varchar(100)          -- TICKET_ASSIGNED, TICKET_RESOLVED, ...
  channel             varchar(20)           -- EMAIL, IN_APP
  subject_template    text
  body_template       text                  -- Thymeleaf
  is_active           boolean
  created_at          timestamptz
  UNIQUE(organization_id, event_type, channel)

notification_preferences
  id                  uuid, PK
  organization_id     uuid
  user_id             uuid                  -- from Identity; no FK, IDs only
  event_type          varchar(100)
  channel             varchar(20)
  enabled             boolean
  UNIQUE(organization_id, user_id, event_type, channel)

notifications
  id                  uuid, PK
  organization_id     uuid                  -- tenant scope carried across the boundary
  recipient_user_id   uuid
  event_type          varchar(100)
  channel             varchar(20)
  subject             varchar(500)
  body                text
  status              varchar(20)           -- PENDING, SENT, FAILED, SUPPRESSED
  attempt_count       int, default 0
  last_error          text, nullable
  correlation_id      varchar(100)          -- traces back to the originating request
  scheduled_at        timestamptz
  sent_at             timestamptz, nullable
  read_at             timestamptz, nullable -- in-app inbox
  created_at          timestamptz

processed_events
  event_id            uuid, PK              -- idempotency: consumed event IDs
  processed_at        timestamptz
```

`organization_id` is present on every row. **Tenant scope must survive the service boundary** — this is non-negotiable and is the highest-risk part of the whole exercise.

Enforce it in Spring the same way EF Core does it in .NET: a Hibernate `@Filter` enabled per request/message, plus an `OrganizationId` value carried on the message envelope and validated on entry. Never derive tenant from anything the caller can freely set.

### 4.4 Event contracts

Owned by the .NET side, published to `/Shared/Contracts`. Versioned from day one.

```jsonc
// routing key: hrms.ticket.assigned.v1
{
  "eventId": "uuid",              // idempotency key
  "eventType": "TICKET_ASSIGNED",
  "version": 1,
  "organizationId": "uuid",       // tenant scope — always present
  "occurredAt": "2026-09-20T12:34:56Z",
  "correlationId": "string",
  "payload": {
    "ticketId": "uuid",
    "ticketNumber": "TKT-ACME-0142",
    "subject": "string",
    "priority": "HIGH",
    "deskName": "IT",
    "assigneeUserId": "uuid",
    "assignedByUserId": "uuid",
    "requesterUserId": "uuid"
  }
}
```

**Release 1.1 event set:**

| Event | Routing key | Recipients |
|---|---|---|
| Ticket created | `hrms.ticket.created.v1` | Desk agents |
| Ticket assigned | `hrms.ticket.assigned.v1` | Assignee |
| Ticket status changed | `hrms.ticket.status-changed.v1` | Requester |
| Ticket commented | `hrms.ticket.commented.v1` | Requester + assignee (internal notes → agents only) |
| Ticket resolved | `hrms.ticket.resolved.v1` | Requester |
| User invited | `hrms.user.invited.v1` | Invited user |
| Password reset requested | `hrms.user.password-reset.v1` | User |

**Payload rule:** events carry enough denormalised data to render a notification without calling back into the monolith. `ticketNumber`, `subject`, and `deskName` are included precisely so Notification never needs to ask Ticketing anything. Chatty callbacks are how a service quietly re-couples itself.

### 4.5 Transactional outbox on the .NET side

The critical correctness piece. Do **not** publish to RabbitMQ inside the request handler — if the broker is down or the transaction rolls back, you get lost or phantom notifications.

```
/Shared/Infrastructure/Outbox
  OutboxMessage.cs        -> entity
  IOutboxWriter.cs        -> AddAsync(evt) — enlists in the current DbContext transaction
  OutboxPublisher.cs      -> BackgroundService, polls and publishes
```

```
outbox_messages
  id                uuid, PK
  organization_id   uuid
  event_type        varchar(100)
  routing_key       varchar(200)
  payload           jsonb
  correlation_id    varchar(100)
  occurred_at       timestamptz
  processed_at      timestamptz, nullable
  attempt_count     int, default 0
  last_error        text, nullable
  INDEX (processed_at) WHERE processed_at IS NULL
```

**Flow:**

1. `TicketService.AssignAsync()` updates the ticket **and** calls `IOutboxWriter.AddAsync(evt)` — both in one `SaveChangesAsync`, one transaction. Either both land or neither does.
2. `OutboxPublisher` (a `BackgroundService`) polls unprocessed rows every 2s with `FOR UPDATE SKIP LOCKED`, publishes to RabbitMQ, stamps `processed_at`.
3. On publish failure: increment `attempt_count`, exponential backoff, alert after 5 failures.
4. Nightly sweep deletes processed rows older than 7 days.

This gives **at-least-once** delivery. Duplicates are possible — which is why `processed_events` exists on the Spring side.

### 4.6 Consumer side (Spring Boot)

```java
@RabbitListener(queues = "notifications.ticket-events")
public void handle(EventEnvelope envelope) {
    if (processedEvents.existsById(envelope.eventId())) return;   // idempotency

    TenantContext.set(envelope.organizationId());                 // tenant scope entry point
    try {
        var recipients = recipientResolver.resolve(envelope);
        var filtered   = preferenceFilter.apply(recipients, envelope.eventType());
        var rendered   = templateRenderer.render(envelope, filtered);
        notificationRepository.saveAll(rendered);                 // PENDING
        processedEvents.save(new ProcessedEvent(envelope.eventId()));
    } finally {
        TenantContext.clear();
    }
}
```

Delivery is a **separate** `@Scheduled` sweep picking up `PENDING` rows. Splitting "decide what to send" from "actually send it" means an SMTP outage never loses a notification and never blocks the consumer.

Failed messages go to a dead-letter queue after 3 redeliveries, with an alert. A DLQ nobody watches is a silent data-loss bug.

### 4.7 API surface

```
POST   /api/v1/notifications/send              -> direct send (internal, service-auth only)
GET    /api/v1/notifications/inbox             -> paged in-app inbox for current user
PATCH  /api/v1/notifications/{id}/read
PATCH  /api/v1/notifications/read-all
GET    /api/v1/notifications/unread-count      -> badge count

GET    /api/v1/notification-templates          -> ?eventType= &channel=
POST   /api/v1/notification-templates          -> org override of a platform default
PUT    /api/v1/notification-templates/{id}
DELETE /api/v1/notification-templates/{id}     -> reverts to platform default
POST   /api/v1/notification-templates/preview  -> render with sample data

GET    /api/v1/notification-preferences        -> current user's matrix
PUT    /api/v1/notification-preferences

GET    /actuator/health
GET    /actuator/prometheus
```

Exposed to the browser through the same gateway/reverse proxy as the .NET API, under `/api/v1/notifications/*`, so the React app sees one origin and one auth scheme. No CORS changes, no second token.

### 4.8 Frontend additions

`/features/notifications` — built entirely from existing shared primitives:

- Bell icon in `AppShell` topbar, unread count polled every 60s
- Dropdown panel: recent 10, "mark all read", link to full inbox
- Inbox page using `DataTable` + `FilterBar`
- Preference matrix (event type × channel checkboxes) in user settings
- Template editor for admins, using `PageHeader` + form primitives + a preview pane

No new design tokens. No new shared components. If this feature needs either, the design system in Release 1 was under-built.

### 4.9 Three-week breakdown

| Week | Deliverables |
|---|---|
| **1** | Gradle + Spring Boot scaffold, Flyway schema, JPA entities, `TenantContext` + Hibernate filter, `POST /notifications/send` with a console sink, Dockerfile, Testcontainers harness, health endpoint |
| **2** | Outbox table + `IOutboxWriter` + `OutboxPublisher` on the .NET side, RabbitMQ in docker-compose, `@RabbitListener` consumer, idempotency via `processed_events`, SMTP sink, retry + DLQ, recipient resolution |
| **3** | Thymeleaf templates for all 7 events, org-level template overrides, preference filtering, in-app inbox endpoints, React notification feature, OpenTelemetry wiring, CI pipeline for the JVM service |

**Exit criteria:** assigning a ticket in the UI produces an email in Mailtrap **and** an in-app inbox row, within 5 seconds, with the correct tenant scope — verified by an automated test proving Org A never receives Org B's notifications.

---

## 5. Phase B — Reporting Service (conditional)

**Trigger:** analytics queries measurably degrade transactional performance, or dashboards need read models genuinely different from the write models. **Not before.**

This is the CQRS trigger the architecture doc already describes — applied locally to one module, as intended, rather than project-wide.

**Shape:** Spring Boot + Spring Data JPA + Spring Batch, reading from a Postgres read replica or maintaining projection tables fed by the same event stream Notification consumes. Read-only; no writes to coordinate; a stale dashboard is an inconvenience, not a correctness bug.

**Scope:** ticket volume and resolution-time trends, desk and agent performance, SLA compliance, attendance and headcount analytics once those modules exist, scheduled report generation and export.

**Why Spring Batch:** chunk-oriented processing, restartability, and job monitoring for scheduled aggregation — genuinely better than hand-rolling this in either stack.

---

## 6. Phase C — Everything Else (do not plan in detail yet)

Detailed planning now would be fiction. What matters is the decision rule.

| Module | Extract when |
|---|---|
| File / Document | Attachment volume makes blob handling a distinct operational concern |
| Ticketing | Deploy cadence must diverge sharply, or team growth creates merge contention |
| Payroll | A client contractually requires isolated payroll infrastructure, or compliance demands a separate audit boundary |
| Employee | Realistically never. It is the shared foundation. |
| Identity | Replace with a bought identity provider rather than extracting a built one |

**Supporting infrastructure, added only when a second service exists:**

- **API gateway** (YARP or nginx) — one origin, one auth scheme, routing to services. Needed from Phase A.
- **Centralised tracing** — OpenTelemetry collector + Jaeger/Tempo. Needed from Phase A; retrofitting during an incident is miserable.
- **Shared contracts repo** — once event schemas are consumed by more than one service, version them somewhere both stacks can consume.
- **Service discovery / orchestration** — ECS, AKS, or Kubernetes. Not needed for two services; needed around four.

---

## 7. Decision Log

| Decision | Choice | Revisit when |
|---|---|---|
| Monolith vs microservices for R1 | Modular monolith | A forcing function from §3 appears |
| First extracted service | Notification | — |
| Notification language | Java / Spring Boot | — |
| Notification database | Own database, not shared schema | Never — this one is load-bearing |
| Delivery guarantee | At-least-once + consumer idempotency | Exactly-once is not worth the cost here |
| Message broker | RabbitMQ | Kafka only if event replay or stream processing is genuinely needed |
| Second extracted service | Reporting, conditional | Analytics degrades transactional performance |
| Identity extraction | Buy, don't build-then-extract | Enterprise SSO requirements appear |

---

## 8. Sequencing Summary

```
Weeks 1-8     Release 1 — Ticketing (ASP.NET Core + React)      [see hrms-final-plan.md]
              ↓ ship, get a design partner using it
Weeks 9-11    Phase A — Notification Service (Spring Boot)
              ↓ outbox, events, gateway, tracing now exist
Weeks 12+     Release 1.1 — attachments, SLA, escalation, analytics
              ↓
Later         Attendance → Payroll (in the monolith)
              ↓
Conditional   Phase B — Reporting Service, only on trigger
```

**Order of risk, lowest first: ship the product, then take the learning, then take the architecture.**
