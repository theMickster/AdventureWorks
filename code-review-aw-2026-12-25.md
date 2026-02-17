# Code Review: Local Changes — 2026-12-25

**Date:** 2026-12-25 | **Reviewed by:** Claude Code

## Summary

| Severity     | Count |
| ------------ | ----- |
| 🛑 Blocker   | 0     |
| ⚠️ Important | 0     |
| ♻️ Refactor  | 3     |

No bugs or security flaws were found. The three findings are a missing test file, missing entries in the repo's app indexes, and an Angular dependency that has no consumer yet, which story 826 explicitly requires.

**Scope:** `git diff HEAD` plus untracked files, because most of this change is new files. The generated `apps/functions-node/package-lock.json` was left out of the diff. The change was written in the same Claude Code session that ran this review; the findings come from separate reviewer agents.

## Findings

### ♻️ Refactor

#### The Application Insights path in telemetry.ts, the production path, has no tests

`apps/functions-node/src/telemetry.ts:7-32`

  <details><summary>Details</summary>

The notification tests never call `startTelemetry`, so `appInsights.defaultClient` is never set and they only reach the local `context.log` fallback on line 31. Line 27, the branch that runs in Azure, is untested:

```ts
appInsights.defaultClient.trackTrace({ message, properties });
```

A regression could lose correlation IDs or store traces twice while the suite stays green. `.claude/CLAUDE.md:66` requires unit tests for new features.

**Required fix:** add `apps/functions-node/test/telemetry.test.ts` with `applicationinsights` mocked, covering:

1. `startTelemetry` does nothing without a connection string.
2. With one, it sets the role name before it starts the SDK.
3. `logTrace` calls `trackTrace` with both properties and does not call `context.log`.

  </details>

#### The new functions-node app is missing from every index that lists each app

`.claude/CLAUDE.md:9-17`

  <details><summary>Details</summary>

Line 9 says "Each application has its own CLAUDE.md", which is no longer true. Both sibling Functions apps are listed in the places below, and `functions-node` is in none of them:

- `.claude/CLAUDE.md:11-17`: the app table. Line 19 also names only `libs/dotnet` as a shared library.
- `.github/copilot-instructions.md:24-32`: the "This monorepo contains" list. It also omits `libs/typescript/event-contracts`.
- `AGENTS.md:8-14`: the area table.
- `infra/SECRETS_INVENTORY.md`: it has a section per Functions app, but none for this app's `AzureSignalRConnectionString`, `ServiceBusConnection`, `AzureWebJobsStorage`, `APPLICATIONINSIGHTS_CONNECTION_STRING` and seven `ServiceBus*TopicName` settings.

**Required fix:** add the app to the existing indexes and its settings to `SECRETS_INVENTORY.md`.

**Decision needed:** either create `apps/functions-node/.claude/CLAUDE.md`, as the sibling apps have, or reword line 9. The repo rules forbid creating documentation files unless you ask.

  </details>

#### Angular takes a cross-workspace dependency for a type that nothing in Angular uses

`apps/angular-web/package.json:47`

  <details><summary>Details</summary>

`OrderStatusChangedEvent` is only re-exported, from `apps/angular-web/libs/shared/util/src/lib/signalr/signalr-connection.model.ts:1` and `apps/angular-web/libs/shared/util/src/index.ts:38`. No component, store or handler uses it, and Angular does not connect to the `notifications` hub yet. The cost is a reworked Dockerfile and a named build context: a plain `docker build` of `apps/angular-web` now fails without it.

**Fix proposed by the reviewer:** remove the dependency, the re-exports and the Docker changes until Angular has a consumer.

**This finding was conditional.** The reviewer and the validator could not see the work item, and both said the finding falls away if a requirement calls for the shared type now. Story 826 does: "Then Notification Hub and Angular both import same OrderStatusChangedEvent interface". The recommendation is therefore to keep it; story 828 adds the consumer.

  </details>

## Reviewed and Dismissed

   <details><summary>🔍 1 initial findings dismissed after validation</summary>

#### Mandatory dependency cool-off rule loses its scope and drifts from its two copies

`.claude/CLAUDE.md:91-92`

**Original confidence:** 76/100

**Dismissed because:** The rule still covers "any package version" without qualification, so the edit drops examples but does not narrow it, and the wording drift from `AGENTS.md:30` and `.github/copilot-instructions.md:45` does not materially hurt maintainability.

   </details>
