---
paths:
  - ".github/workflows/**"
  - "azure-pipelines.yml"
  - "pipelines/**"
  - "infra/**"
---

# CI/CD and Infrastructure Rules

## Gitignored Files Do Not Exist in CI

`environment.development.ts` and similar dev files are gitignored. CI commands must use explicit `--configuration` flags or `--exclude` to avoid referencing them.

## Nx Tests: App ≠ Workspace

`nx test <app>` runs ONE project's tests. Use `nx run-many -t test` to run all libraries. Always verify the test count, not just pass/fail.

## CI Cache Keys Must Hit

Never put commit SHA or build ID in primary cache keys. For pnpm, cache the store (`PNPM_CONFIG_STORE_DIR`), not `node_modules`.

Do not cache NuGet packages in Azure Pipelines. The saved folder is never pruned, so it grew to 4.8 GB when the largest job needs about 2 GB, and saving it needs a second copy on an agent disk that is already about 95% full.

## GitHub Actions

Every `uses:` in `.github/workflows/` MUST be pinned to the full commit SHA of the latest stable release (verified signed, with a `# vX.Y.Z` comment), never a tag or branch.

## Azure Pipelines

- Use `PublishPipelineArtifact@1` / `DownloadPipelineArtifact@2` (not deprecated v1)
- Use `continueOnError: true` on tasks, never `|| true` in scripts
- Deployment jobs: use `$(Build.SourcesDirectory)` for absolute paths, not relative
- Cross-RG deployment names: `{name}-${environment}` to avoid collisions

## Verify Azure Resource Names

Run `az resource list` before writing Bicep or docs. Never assume names follow a convention.

## Bicep Layout

- `infra/main.bicep` is the orchestrator; modules live under `infra/modules/`. Four modules (`sqlServer`, `sqlDatabase`, `keyVault`, `appInsights`) are not referenced by `main.bicep`.
- `parameters.dev.json` and `parameters.prod.json` hold environment-specific values. No secrets in param files.
- `infra/functions-platform.bicep` is a second, separately deployed entry point with its own `functions-platform.parameters.dev.json`: the Notification Hub and optional Go Function Apps (one Flex plan each), SignalR, the seven event topics, the data storage account and two Cosmos containers. It never redeploys anything `main.bicep` owns.
- `infra/container-registry.bicep` is a third, separately deployed entry point with no parameter file: the Basic registry that holds the SQL Server baseline image `pipelines/templates/start-sql-server.yml` pulls.
- Deploying `main.bicep` replaces the API's app settings and drops every one `deploy-stage.yml` adds, so the API does not start until the next pipeline run.
- Validate with `az bicep build --file infra/main.bicep` and the same for `infra/functions-platform.bicep` and `infra/container-registry.bicep`
- Deploy strategy: one resource group; shared App Service plan; per-environment API and Web App Services. Service Bus (`mick-adventureworks-events`) and the Cosmos account (`mickcosmos`) are pre-existing and shared by every environment: `modules/serviceBus.bicep` manages only one environment's topic, subscriptions, filter rules and queue (name suffix `-dev`, none for prod, `-local` when `provisionLocalMessaging` is true) and the role assignments on them, and it deploys when `deploySalesOrderSaga` or `deployBomCostFunction` is true. Two optional stacks: the saga (storage, Flex function app) gated by `deploySalesOrderSaga`, and the BOM cost Rust Function App (storage, Function App on the shared plan, Key Vault access policy, Cosmos role assignment) gated by `deployBomCostFunction`. App Insights and Key Vault are pre-existing (Key Vault in `keyVaultResourceGroup`). SQL is not deployed by Bicep.
