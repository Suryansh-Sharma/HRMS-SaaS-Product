---
version: alpha
name: HRMS-Slate
description: >
  A dense, light operations UI for a multi-tenant HRMS. The content canvas is
  cool slate-white, the navigation rail is near-black, and a single product blue
  carries primary actions, active nav, and focus. Hierarchy comes from hairline
  borders and type weight, not glow, glass, or lifted cards. Built for tables,
  forms, and status workflows that people scan all day.

colors:
  primary: "#3B6FF5"
  primary-hover: "#2F5DE0"
  primary-subtle: "#EEF3FF"
  on-primary: "#FFFFFF"
  ink: "#0F1419"
  body: "#3D4654"
  muted: "#6B7280"
  disabled: "#9CA3AF"
  canvas: "#F4F5F7"
  surface: "#FFFFFF"
  surface-subtle: "#F0F2F5"
  sidebar: "#0B0D12"
  sidebar-hover: "#161A22"
  sidebar-active: "#1C2330"
  on-sidebar: "#E8EAED"
  on-sidebar-muted: "#9AA3B2"
  hairline: "#E6E8EC"
  hairline-strong: "#D5D8DE"
  success: "#178A4C"
  success-subtle: "#E8F6EE"
  warning: "#C47B09"
  warning-subtle: "#FFF6E5"
  danger: "#D12D2D"
  danger-subtle: "#FDECEC"
  info: "#0E7490"
  info-subtle: "#E6F6FA"
  status-open: "#0E7490"
  status-in-progress: "#3B6FF5"
  status-waiting: "#C47B09"
  status-resolved: "#178A4C"
  status-closed: "#6B7280"
  status-present: "#178A4C"
  status-absent: "#D12D2D"
  status-half-day: "#C47B09"
  status-on-leave: "#0E7490"
  leave-pending: "#C47B09"
  leave-approved: "#178A4C"
  leave-rejected: "#D12D2D"
  priority-low: "#6B7280"
  priority-medium: "#0E7490"
  priority-high: "#C47B09"
  priority-urgent: "#D12D2D"

typography:
  display:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 30px
    fontWeight: 600
    lineHeight: 36px
    letterSpacing: -0.6px
  h1:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 24px
    fontWeight: 600
    lineHeight: 32px
    letterSpacing: -0.4px
  h2:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 20px
    fontWeight: 600
    lineHeight: 28px
    letterSpacing: -0.3px
  h3:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 16px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: -0.2px
  body:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 20px
    letterSpacing: 0
  body-strong:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 14px
    fontWeight: 500
    lineHeight: 20px
    letterSpacing: 0
  small:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 13px
    fontWeight: 400
    lineHeight: 18px
    letterSpacing: 0
  caption:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 12px
    fontWeight: 500
    lineHeight: 16px
    letterSpacing: 0.04em
  mono:
    fontFamily: "JetBrains Mono, ui-monospace, monospace"
    fontSize: 12px
    fontWeight: 500
    lineHeight: 16px
    letterSpacing: 0
  button:
    fontFamily: "Inter, system-ui, sans-serif"
    fontSize: 14px
    fontWeight: 500
    lineHeight: 20px
    letterSpacing: 0

rounded:
  none: 0px
  sm: 4px
  md: 8px
  lg: 12px
  full: 9999px

spacing:
  xxs: 4px
  xs: 8px
  sm: 12px
  md: 16px
  lg: 24px
  xl: 32px
  xxl: 48px
  section: 64px

components:
  button-primary:
    backgroundColor: "{colors.primary}"
    textColor: "{colors.on-primary}"
    typography: "{typography.button}"
    rounded: "{rounded.md}"
    padding: 8px 14px
    height: 36px
  button-secondary:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    typography: "{typography.button}"
    rounded: "{rounded.md}"
    padding: 8px 14px
    height: 36px
  button-ghost:
    backgroundColor: transparent
    textColor: "{colors.body}"
    typography: "{typography.button}"
    rounded: "{rounded.md}"
    padding: 8px 12px
    height: 36px
  button-danger:
    backgroundColor: "{colors.danger}"
    textColor: "{colors.on-primary}"
    typography: "{typography.button}"
    rounded: "{rounded.md}"
    padding: 8px 14px
    height: 36px
  input:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    typography: "{typography.body}"
    rounded: "{rounded.md}"
    padding: 8px 12px
    height: 36px
  card:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.md}"
    padding: 16px
  table:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.body}"
    rounded: "{rounded.md}"
    padding: 0px
  badge:
    typography: "{typography.caption}"
    rounded: "{rounded.sm}"
    padding: 2px 8px
  sidebar:
    backgroundColor: "{colors.sidebar}"
    textColor: "{colors.on-sidebar}"
    width: 248px
  topbar:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    height: 56px
---

# HRMS Design System

Read this file before writing or changing any UI. Match the tokens, type scale, spacing, and component rules. Feature folders never invent colour, radius, or type size.

Visual references: Linear product density and hairline precision; Cal.com / Notion light SaaS canvas. This is an original HRMS system, not a copy of those brands, and not the PrepTrack dark theme.

## 1. Visual Theme & Atmosphere

HRMS Slate is a modern operations product. It should feel calm, exact, and fast to scan.

- Light content canvas `{colors.canvas}` (`#F4F5F7`) with white surfaces `{colors.surface}`.
- Near-black sidebar `{colors.sidebar}` (`#0B0D12`) so the shell feels like a current product app.
- One accent: `{colors.primary}` (`#3B6FF5`). Used for primary buttons, active nav, links, and focus. Never as a decorative wash.
- Density is compact. Default type is 14px. Tables are the main surface.
- Depth is a 1px `{colors.hairline}` border. No glow, no glass blur, no hover lift.
- Status colour is semantic and identical on every screen.

**Key characteristics**

- One product, every module: Employees, Attendance, Leave, Tickets, Settings share the same shell and components.
- Dark rail, light work area.
- Hairline borders over shadows.
- Inter for UI, JetBrains Mono for IDs.
- Primary action sits top-right of the page header.

## 2. Color Palette & Roles

Map every YAML colour to a CSS variable in `hrms-frontend/src/styles/tokens.css`. Components use the variable, never the hex.

### Brand and accent

- **Primary** `{colors.primary}` `#3B6FF5`: primary CTA, active sidebar item, text links, focus ring.
- **Primary hover** `{colors.primary-hover}` `#2F5DE0`: hover on primary CTA.
- **Primary subtle** `{colors.primary-subtle}` `#EEF3FF`: selected table row, subtle chip background.
- **On primary** `{colors.on-primary}` `#FFFFFF`: text on primary and danger buttons.

### Surfaces

- **Canvas** `{colors.canvas}` `#F4F5F7`: app background behind the content pane.
- **Surface** `{colors.surface}` `#FFFFFF`: tables, cards, dialogs, topbar, inputs.
- **Surface subtle** `{colors.surface-subtle}` `#F0F2F5`: table header, hover row, muted wells.
- **Sidebar** `{colors.sidebar}` `#0B0D12`: left navigation.
- **Sidebar hover / active** `{colors.sidebar-hover}` `#161A22`, `{colors.sidebar-active}` `#1C2330`.

### Text

- **Ink** `{colors.ink}` `#0F1419`: titles, primary cell text.
- **Body** `{colors.body}` `#3D4654`: default copy.
- **Muted** `{colors.muted}` `#6B7280`: helper text, timestamps, placeholders.
- **Disabled** `{colors.disabled}` `#9CA3AF`.
- **On sidebar** `{colors.on-sidebar}` `#E8EAED` / `{colors.on-sidebar-muted}` `#9AA3B2`.

### Lines

- **Hairline** `{colors.hairline}` `#E6E8EC`: default border.
- **Hairline strong** `{colors.hairline-strong}` `#D5D8DE`: input border.

### Semantic

- Success `{colors.success}` `#178A4C` on `{colors.success-subtle}` `#E8F6EE`
- Warning `{colors.warning}` `#C47B09` on `{colors.warning-subtle}` `#FFF6E5`
- Danger `{colors.danger}` `#D12D2D` on `{colors.danger-subtle}` `#FDECEC`
- Info `{colors.info}` `#0E7490` on `{colors.info-subtle}` `#E6F6FA`

### Status, leave, attendance, priority

`StatusBadge` receives a status key and looks up the token. Screens never pass a colour.

| Token | Hex | Used for |
|---|---|---|
| `{colors.status-open}` | `#0E7490` | Ticket open |
| `{colors.status-in-progress}` | `#3B6FF5` | Ticket in progress |
| `{colors.status-waiting}` | `#C47B09` | Ticket waiting |
| `{colors.status-resolved}` | `#178A4C` | Ticket resolved |
| `{colors.status-closed}` | `#6B7280` | Ticket closed |
| `{colors.status-present}` | `#178A4C` | Attendance present |
| `{colors.status-absent}` | `#D12D2D` | Attendance absent |
| `{colors.status-half-day}` | `#C47B09` | Half day |
| `{colors.status-on-leave}` | `#0E7490` | On leave |
| `{colors.leave-pending}` | `#C47B09` | Leave pending |
| `{colors.leave-approved}` | `#178A4C` | Leave approved |
| `{colors.leave-rejected}` | `#D12D2D` | Leave rejected |
| `{colors.priority-low}` | `#6B7280` | Priority low |
| `{colors.priority-medium}` | `#0E7490` | Priority medium |
| `{colors.priority-high}` | `#C47B09` | Priority high |
| `{colors.priority-urgent}` | `#D12D2D` | Priority urgent |

Badge recipe: text = status colour, background = matching subtle token, no border or a 1px border at 20% of the status colour.

## 3. Typography Rules

Self-host Inter via `@fontsource-variable/inter`. Self-host JetBrains Mono for IDs only. No Google Fonts CDN.

| Role | Token | Size / line | Weight | Tracking | Use |
|---|---|---|---|---|---|
| Display | `{typography.display}` | 30 / 36 | 600 | -0.6px | Dashboard hero only |
| Page title | `{typography.h1}` | 24 / 32 | 600 | -0.4px | `PageHeader` title |
| Section | `{typography.h2}` | 20 / 28 | 600 | -0.3px | Dialog titles, section heads |
| Card title | `{typography.h3}` | 16 / 24 | 600 | -0.2px | Card headers |
| Body | `{typography.body}` | 14 / 20 | 400 | 0 | Default: tables, forms, nav |
| Body strong | `{typography.body-strong}` | 14 / 20 | 500 | 0 | Labels, emphasised cells |
| Small | `{typography.small}` | 13 / 18 | 400 | 0 | Helper text, timestamps |
| Caption | `{typography.caption}` | 12 / 16 | 500 | 0.04em | Badges, table headers, uppercase |
| Mono | `{typography.mono}` | 12 / 16 | 500 | 0 | Ticket numbers, employee codes |
| Button | `{typography.button}` | 14 / 20 | 500 | 0 | All buttons |

**Principles**

- 14px body is deliberate. This is a data application.
- Numeric columns use `font-variant-numeric: tabular-nums`.
- Do not use weight 700+ for page titles.
- Do not use display size outside the dashboard.
- Table headers are caption, uppercase, muted.

## 4. Component Stylings

Only shared components may define visual styling. Feature pages compose them.

### Buttons

**`button-primary`** — fill `{colors.primary}`, text `{colors.on-primary}`, height 36px, radius `{rounded.md}`, padding 8×14. Hover: `{colors.primary-hover}`. Focus: 2px ring `{colors.primary}`, 2px offset. Disabled: opacity 0.5, no pointer. No glow. No translateY.

**`button-secondary`** — fill `{colors.surface}`, 1px `{colors.hairline-strong}`, text `{colors.ink}`. Hover: `{colors.surface-subtle}`.

**`button-ghost`** — transparent, text `{colors.body}`. Hover: `{colors.surface-subtle}`.

**`button-danger`** — fill `{colors.danger}`, text white. Never used as the page primary unless the action is destructive and confirmed.

One primary button per page header. Destructive actions are never primary-blue.

### Inputs

**`input`** — height 36px, fill `{colors.surface}`, 1px `{colors.hairline-strong}`, radius `{rounded.md}`, text 14px. Placeholder `{colors.muted}`. Focus: border `{colors.primary}` plus 3px `{colors.primary-subtle}` ring. Error: border `{colors.danger}`, helper text `{colors.danger}` at 12px.

`FormField` = label (`body-strong`) + control + helper/error. Labels sit above the control, never inside as the only label.

### Cards and metric tiles

**`card`** — `{colors.surface}`, 1px `{colors.hairline}`, radius `{rounded.md}`, padding 16px. No drop shadow. Hover does not lift the card.

Dashboard metric: caption label, 24px tabular value, optional muted delta. Same card chrome.

### Tables

**`table`** — white surface, 1px hairline, radius `{rounded.md}`, sticky header on `{colors.surface-subtle}`. Row height 44px. Hover row `{colors.surface-subtle}`. Selected row `{colors.primary-subtle}`. Cell text 14px. IDs in mono. Numbers tabular. Empty, loading, and error go through `DataState`.

Default page size 25. Newest first unless the screen says otherwise.

### Badges

**`badge`** — caption type, radius `{rounded.sm}`, padding 2×8. Colour comes from status tokens only.

### Navigation

**`sidebar`** — 248px, `{colors.sidebar}`. Item height 36px, 14px, `{colors.on-sidebar-muted}`. Hover `{colors.sidebar-hover}`. Active: `{colors.sidebar-active}` plus a 2px `{colors.primary}` left bar. Icons 16px, same colour as the label.

**`topbar`** — 56px, white, bottom hairline. Holds org name, search or command slot, notification bell, user menu.

**`PageHeader`** — breadcrumb in small muted, title in h1, optional description, primary action on the right. Every authenticated page uses it.

### Overlays

Dialogs and drawers use Radix via shadcn. Radius `{rounded.lg}` for dialogs, `{rounded.md}` for drawers. Overlay `rgba(15, 20, 25, 0.4)`. Esc closes. Focus is trapped. `ConfirmDialog` is the only destructive confirm pattern.

Toasts: success 3s, error stays until dismissed. One toast system: sonner.

## 5. Layout Principles

- Spacing base is 4px. Allowed steps: 4, 8, 12, 16, 24, 32, 48, 64. Nothing off-scale.
- App shell: sidebar 248px, topbar 56px, content padding 24px, content max width 1440px.
- Page structure is always: `PageHeader` → optional `FilterBar` → content (`DataTable`, form, or detail).
- Forms max width 720px unless the form is a settings two-column layout.
- Detail pages: header, then a 2-column split on desktop (main + side meta), stacked below 1024px.
- Whitespace is tight. Do not add marketing-style 80–96px section gaps inside the app.

## 6. Depth & Elevation

Three shadows only, and sparingly:

- `--shadow-card`: none by default. Cards use borders.
- `--shadow-dropdown`: `0 8px 24px rgba(15, 20, 25, 0.08)` for menus and popovers.
- `--shadow-dialog`: `0 16px 40px rgba(15, 20, 25, 0.16)` for dialogs.

No coloured glow. No backdrop blur on the topbar. Sidebar and content separate with a hairline, not a shadow.

## 7. Do's and Don'ts

### Do

- Read this file before any UI change.
- Put hex values only in `DESIGN.md` and `tokens.css`.
- Use shared components for every list, form, badge, empty state, and page header.
- Keep status colours identical across table, detail, dashboard, and timeline.
- Use `{colors.primary}` scarcely: CTA, active nav, link, focus.
- Keep the sidebar dark and the work area light.

### Don't

- Don't copy PrepTrack, Linear, or Cal.com tokens into this repo.
- Don't use glow, glassmorphism, gradient heroes, or card hover lift.
- Don't introduce a second brand accent.
- Don't put raw hex or raw `px` font sizes in `/features`.
- Don't use MUI. The stack is Tailwind + shadcn.
- Don't make dark mode the default. Dark mode, if added later, is a token override.
- Don't style a one-off table or button inside a feature folder.
- Don't use pill buttons except for badges and avatars.

## 8. Responsive Behavior

| Name | Width | Change |
|---|---|---|
| Desktop | ≥ 1280px | Full sidebar, tables, 24px page padding |
| Laptop | 1024–1279px | Sidebar stays, content padding 16px |
| Tablet | 768–1023px | Sidebar collapses to 64px icons |
| Mobile | < 768px | Sidebar becomes a drawer; tables become stacked rows; page padding 16px |

**Touch targets:** buttons and inputs stay ≥ 36px on desktop and ≥ 44px on touch viewports.

**Collapsing:** filter chips wrap; primary action stays visible; dialogs become full-width sheets under 768px.

## 9. Agent Prompt Guide

Before writing UI:

1. Read `DESIGN.md`.
2. Use tokens from `hrms-frontend/src/styles/tokens.css`. If that file does not exist yet, create it from this spec first.
3. Compose `AppShell`, `PageHeader`, `DataTable`, `FilterBar`, `FormField`, `StatusBadge`, `DataState`.
4. Do not invent a new visual style for a feature.

Quick colour reference:

```
canvas #F4F5F7
surface #FFFFFF
sidebar #0B0D12
primary #3B6FF5
ink #0F1419
muted #6B7280
hairline #E6E8EC
success #178A4C
warning #C47B09
danger #D12D2D
```

Ready prompt:

> Build this screen with DESIGN.md. Light canvas, dark sidebar, 14px Inter, hairline borders, one primary blue. Use shared HRMS components. No hex in feature files. No PrepTrack styling.

## Implementation map

| Spec | Code |
|---|---|
| YAML tokens | `hrms-frontend/src/styles/tokens.css` |
| Tailwind theme | maps to those CSS variables |
| Primitives | `hrms-frontend/src/shared/ui` (shadcn) |
| Product components | `hrms-frontend/src/shared/components` |
| Living catalog | `/design-system` route in Phase 0 |

When a token changes, update this file and `tokens.css` in the same change.

## Known Gaps

- Dark mode is not specified. Add it later as a token override, not a second design system.
- Motion is limited to 150ms colour/opacity transitions. No page choreography.
- Illustration style for empty states is not locked. Use a muted icon plus title, description, and one action until then.
- Print styles for payslips belong to Release 2.
