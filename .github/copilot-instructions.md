# AdventureWorks Copilot Instructions

Purpose: provide repo-wide defaults for AI contributions. Keep diffs small, preserve existing architecture, and read the nearest scoped instruction file before changing app-specific code.

## Instruction Hierarchy

Use the most specific guidance that applies to the files you are touching:

- Repo-wide defaults: `.github/copilot-instructions.md`
- API-specific GitHub Copilot guidance: `.github/instructions/api-dotnet.instructions.md`
- Angular-specific GitHub Copilot guidance: `.github/instructions/angular-web.instructions.md`
- DbUp-specific guidance: `.github/instructions/dbup.instructions.md`
- Functions-specific GitHub Copilot guidance: `.github/instructions/functions-dotnet.instructions.md`
- Rust Functions-specific GitHub Copilot guidance: `.github/instructions/functions-rust.instructions.md`
- Notification Hub Functions guidance: `apps/functions-node/.claude/CLAUDE.md`
- API Claude-specific guidance: `apps/api-dotnet/.claude/CLAUDE.md`
- API implementation/testing walkthroughs:
  - `apps/api-dotnet/.claude/guides/adding-features.md`
  - `apps/api-dotnet/.claude/guides/testing-guide.md`

When guidance overlaps, prefer the more specific file.

## Repository Structure

This monorepo contains:

- `apps/api-dotnet/` — .NET 10 API
- `apps/angular-web/` — Angular 22 + Nx frontend
- `apps/functions-dotnet/` — .NET 10 isolated-worker Azure Functions (Sales Order Saga)
- `apps/functions-rust/` — Rust Azure Functions custom handler (BOM cost explosion)
- `apps/functions-node/` — TypeScript Azure Functions (Notification Hub: Service Bus events to SignalR)
- `libs/typescript/event-contracts/` — event payload types shared by `apps/functions-node` and Angular
- `database/dbup/` — DbUp migration tooling
- `database/sql-change-automation/` — SQL Change Automation project
- `tools/console-apps/` — utility console apps

## Repo-Wide Rules

- Keep changes targeted. Do not refactor unrelated code while implementing a feature or fix.
- Match existing naming, file placement, and architectural boundaries.
- Use only existing build, test, lint, and formatting tools already present in the touched app.
- Never introduce secrets, credentials, or environment-specific values into committed files.
- Prefer explicit, user-visible behavior over implicit assumptions.
- Add or update tests when behavior changes, especially for failure paths and regressions.

## Dependency Security

**Dependency security: 7-day cool-off (MANDATORY).** Never add, upgrade, pin, or recommend any package version (npm, NuGet, Cargo, container image, GitHub Action, or anything else from a public registry) published fewer than 7 days (168 hours) ago, even if it is the `latest` tag and even for a security fix; if the only fix is younger than 7 days, stop and ask the user. Before proposing a version, build candidates from the registry's `versions` list plus dist-tags (the `time` field also lists unpublished versions), then confirm the publish date. pnpm projects enforce the cool-off with `minimumReleaseAge: 10080` in `pnpm-workspace.yaml`; never lower it, add a `minimumReleaseAgeExclude` or `trustPolicyExclude` entry, or set an `allowBuilds` entry to `true` without asking, and never install with `@latest`, `ng update`, or `nx migrate` defaults without pinning explicit eligible versions. After any lockfile change run `pnpm audit` and `pnpm audit signatures` and report the results.

## Cross-Cutting Quality Guardrails

- Thread cancellation/abort intent through async flows when the stack supports it.
- Keep exception and failure behavior intentional; the nearest scoped instruction file defines app-specific policies.
- Public-by-exception behavior must be explicit and documented close to the code.

## Validation Commands

Use the commands appropriate to the app you changed.

### API

Run from `apps/api-dotnet/`:

```bash
dotnet build AdventureWorks.sln
dotnet test AdventureWorks.sln
```

### Angular

Run from `apps/angular-web/`:

```bash
pnpm run lint
pnpm run test
pnpm run build
```

## Angular URL-Param Sync Patterns

- **Reactive subscription only** (`route.queryParams` + `takeUntilDestroyed` in `ngOnInit`): All Angular list components subscribe to `route.queryParams` reactively. For server-side components, the subscription is the sole driver of store/API calls — action methods only write to the URL. For client-side components, the subscription updates filter/sort signals; data loads once separately. **Never use `route.snapshot.queryParams` to restore list state** — snapshot reads do not re-fire on in-place browser back/forward navigation, which causes stale state after history navigation.

## Dashboard Drill-Down Navigation

Dashboard drillable elements (trend chart data points, territory rows) navigate to `/sales/orders` with pre-set query params. Territory rows with `orderCount === 0` are non-interactive. The "View Orders" link on `SalesPersonDetailComponent` navigates to `/sales/orders?salesPersonId={id}`.

## Real-Time Infrastructure

A SignalR hub is present at `/hubs/dashboard` (`DashboardHub`). New command handlers that mutate entities should inject `IPublisher` and call `await _publisher.Publish(new EntityChangedNotification { ... }, cancellationToken)` after the repository call — this fans out to the SignalR broadcast and the ActivityLog persistence handler automatically. See `apps/api-dotnet/.claude/CLAUDE.md` → Real-Time Infrastructure for full details.

## When Unsure

- Read the nearest scoped instruction file first.
- Prefer established patterns already present in the target app.
- Default to explicit, reversible, low-risk changes.
