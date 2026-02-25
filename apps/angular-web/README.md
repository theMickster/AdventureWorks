# AdventureWorks Cycling - Angular Web Application

Angular 22 frontend for AdventureWorks Cycling, built with Nx 24.x monorepo architecture.

## Quick Start

```bash
cd apps/angular-web
pnpm install
pnpm exec nx serve adventureworks-web
# Open http://localhost:4200
```

## Architecture

### Workspace Structure

```
apps/
  adventureworks-web/          # Main Angular application
  adventureworks-web-e2e/      # Playwright E2E tests
libs/
  shared/
    app-layout/             # App shell layout with nav (type:feature, scope:shared)
    data-access/               # Shared models/DTOs, API contracts (type:data-access, scope:shared)
    ui/                        # Shared UI components (type:ui, scope:shared)
    util/                      # Shared utilities, auth, http, theme (type:util, scope:shared)
  sales/
    data-access/               # Sales SignalStores, models, API service (type:data-access, scope:sales)
    feature-dashboard/         # Sales KPI dashboard (type:feature, scope:sales)
    feature-orders/            # Sales order list/detail/analytics (type:feature, scope:sales)
    feature-sales-persons/     # Sales person list/detail/create/edit (type:feature, scope:sales)
    feature-customers/         # Customer list/detail (type:feature, scope:sales)
    feature-stores/            # Store list/detail/create/edit (type:feature, scope:sales)
    ui-trend-chart/            # Chart.js trend chart (type:ui, scope:sales)
  hr/
    data-access/               # HR models, EmployeeStore, API service (type:data-access, scope:hr)
    feature-dashboard/         # HR KPI dashboard, headcount and tenure charts (type:feature, scope:hr)
    feature-departments/       # Department list/detail/create/edit (type:feature, scope:hr)
    feature-employees/         # Employee create wizard, detail/edit, lifecycle modals (type:feature, scope:hr)
    feature-history/           # Employee department and pay history timelines (type:feature, scope:hr)
    feature-org-chart/         # Interactive org chart (type:feature, scope:hr)
  manufacturing/
    data-access/               # WorkOrderStore, models, API service (type:data-access, scope:manufacturing)
    feature-work-orders/       # Work order list/detail and manufacturing KPI dashboard (type:feature, scope:manufacturing)
  purchasing/
    data-access/               # VendorStore, models, API service (type:data-access, scope:purchasing)
    feature-vendors/           # Vendor list/detail, purchase order detail, purchasing analytics (type:feature, scope:purchasing)
    ui-pareto-chart/           # Chart.js Pareto chart (type:ui, scope:purchasing)
  public/
    feature-landing/           # Public landing page (type:feature, scope:public)
```

### Library Dependency Rules

Libraries are tagged by **type** and **scope**. Dependencies are enforced by ESLint module boundaries:

```
feature      -> feature, ui, data-access, util
ui           -> ui, util
data-access  -> data-access, util
util         -> util only
```

Domain scopes: `shared`, `sales`, `hr`, `manufacturing`, `purchasing`, `public`. A domain library can only depend on its own scope or `shared`.

### Import Paths

All libraries use the `@adventureworks-web/` prefix:

```typescript
import { SomeComponent } from '@adventureworks-web/shared/ui';
import { someUtil } from '@adventureworks-web/shared/util';
```

## Technology Stack

| Technology | Version | Purpose                                 |
| ---------- | ------- | --------------------------------------- |
| Angular    | 22.2    | UI framework (zoneless, Signals-based)  |
| Nx         | 24.0    | Monorepo tooling, caching, generators   |
| TypeScript | 6.0     | Language (strict mode, all 6 flags)     |
| esbuild    | -       | Build bundler (via @angular/build)      |
| Vitest     | -       | Unit testing (@angular/build:unit-test) |
| Playwright | -       | E2E testing                             |
| Tailwind   | 4.3     | Utility-first CSS framework             |
| DaisyUI    | 5.7     | Tailwind component library              |
| MSAL       | 6.x     | Microsoft Entra ID authentication       |

## Design System

**Alpine Circuit v2** color system with light/dark theme support via CSS custom properties.

| Color             | Light     | Dark      | Use                 |
| ----------------- | --------- | --------- | ------------------- |
| Primary (Cyan)    | `#0891b2` | `#22d3ee` | Headers, links, nav |
| Secondary (Slate) | `#64748b` | `#94a3b8` | Body text, borders  |
| Accent (Teal)     | `#14b8a6` | `#2dd4bf` | Success, highlights |
| Pop (Crimson)     | `#dc2626` | `#f87171` | CTAs, sale badges   |

- Global styles: `apps/adventureworks-web/src/styles.css` (Tailwind v4, not SCSS)
- Themes: `alpine-circuit` (light) + `alpine-circuit-dark` via DaisyUI `@plugin` directives

## Authentication

Microsoft Entra ID authentication via `@azure/msal-angular` v6 (redirect flow).

- **Config**: `libs/shared/util/src/lib/auth/msal-config.ts` — factory functions for MSAL instance, interceptor, and guard
- **Service**: `libs/shared/util/src/lib/auth/auth.service.ts` — signal-based `AuthService` wrapping MSAL
- **Routes**: `/auth` handles redirect callback (`MsalRedirectComponent`), `/login-failed` is unguarded fallback
- **Guard**: `MsalGuard` on the shell route protects all authenticated pages
- **Token attachment**: `MsalInterceptor` (class-based, via `withInterceptorsFromDi()`) auto-attaches Bearer tokens to API calls
- **Environment**: Auth settings in `environment.ts` use deployment placeholders (`__ENTRA_*__`); dev values in gitignored `environment.development.ts`

## Real-time updates (SignalR)

- **Services**: in `libs/shared/util/src/lib/signalr/`, `SignalrService` connects to the API's dashboard hub and `NotificationHubService` to the Notification Hub (`apps/functions-node`). Both extend `HubConnectionService`
- **Notification events**: `apps/adventureworks-web/src/app/notification-events.ts` turns each hub event into a 15-second toast, an entry in the header's notification center, and, for orders and employees, a store refresh
- **Lifecycle wiring**: `apps/adventureworks-web/src/app/app.config.ts` reacts to auth state and connects/disconnects SignalR
- **Notification center**: holds the last 50 live events in memory only. They can include employee data, so never write them to browser storage; a reload clears them
- **Logout cleanup**: `AuthService.logout()` disconnects both hubs and clears notifications before MSAL redirect logout
- **Environment**: `environment.signalr.hubUrl` and `environment.notificationHub` use placeholders (`__SIGNALR_HUB_URL__`, `__NOTIFICATION_HUB_URL__`) in `environment.ts`; the notification hub is optional, and a blank URL leaves it off

## Commands

```bash
# Development
pnpm exec nx serve adventureworks-web        # Dev server on :4200
pnpm exec nx build adventureworks-web        # Production build

# Testing
pnpm exec nx test adventureworks-web         # App project unit tests only (Vitest)
pnpm exec nx run-many -t test                # Unit tests for the app and every lib
pnpm exec nx test adventureworks-web --coverage
pnpm exec nx e2e adventureworks-web-e2e      # E2E tests (Playwright)

# Linting
pnpm exec nx lint adventureworks-web

# Workspace-wide
pnpm exec nx affected -t build              # Build changed projects only
pnpm exec nx affected -t test               # Test changed projects only
pnpm exec nx graph                          # Visual dependency graph

# Generate new library
pnpm exec nx g @nx/angular:library \
  --directory=libs/{scope}/{type}-{name} \
  --tags="type:{type},scope:{scope}" \
  --importPath=@adventureworks-web/{scope}/{type}-{name} \
  --standalone=true --prefix=aw --no-interactive
```

## Build Optimization

Production builds (`--configuration=production`) include:

- AOT compilation (inherent with esbuild)
- No source maps
- Output hashing
- Bundle budgets: 750kB warn / 1MB error (initial), 4kB warn / 8kB error (component styles)
- Current initial bundle: ~855kB (includes MSAL ~250kB)
