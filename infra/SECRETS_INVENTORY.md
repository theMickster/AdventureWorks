# Secrets Inventory — AdventureWorks

Single reference for how every configuration value flows across environments.

## API Configuration (.NET)

| Config Key                     | Local Dev                     | Docker                             | ADO Pipeline (Dev)                | ADO Pipeline (Prod)              | Azure Runtime                                             |
| ------------------------------ | ----------------------------- | ---------------------------------- | --------------------------------- | -------------------------------- | --------------------------------------------------------- |
| SQL Connection String          | User Secrets                  | `CONNECTION_STRING` env var        | Key Vault linked var              | Key Vault linked var             | Pipeline `AzureAppServiceSettings@1` (from Key Vault linked var group) |
| Key Vault URI                  | User Secrets                  | Dummy in `appsettings.Docker.json` | `keyVaultUri` pipeline var        | `keyVaultUri` pipeline var       | `KeyVault__VaultUri` Bicep app setting                    |
| App Insights Connection String | User Secrets                  | Dummy in `appsettings.Docker.json` | Key Vault linked var              | Key Vault linked var             | `ApplicationInsights__ConnectionString`, set by the pipeline; the API does not read the Bicep `APPLICATIONINSIGHTS_CONNECTION_STRING` setting at startup |
| Active connection string name  | `appsettings.json` (`AdventureWorks`) | `appsettings.Docker.json`  | N/A                               | N/A                              | `EntityFrameworkCoreSettings__CurrentConnectionStringName` (`AdventureWorks_Azure`), set by the pipeline |
| Entra sign-in (`AzureAd`)      | User Secrets                  | N/A                                | `entraAuthority` pipeline var and Key Vault linked var | `entraAuthority` pipeline var and Key Vault linked var | `AzureAd__Authority` and `AzureAd__ClientId`, set by the pipeline |
| Allowed web origin (CORS)      | Any `localhost` origin        | N/A                                | N/A                               | N/A                              | `Cors__AllowedOrigins__0`, set by the pipeline |
| Service Bus (domain events)    | Aspire (Service Bus emulator); unset otherwise | N/A (publishing is off)            | N/A                               | N/A                              | Dev: `ServiceBusConnection__fullyQualifiedNamespace`, set by the pipeline (managed identity). Prod: unset, so publishing is off |
| Event topic names              | Aspire                        | N/A                                | N/A                               | N/A                              | Dev: `ServiceBusEmployeeHiredTopicName` and `ServiceBusEmployeeTerminatedTopicName`, set by the pipeline; required once Service Bus is set |
| ASPNETCORE_ENVIRONMENT         | VS Code `launch.json` env var | `Docker` (docker-compose)          | Bicep app setting (`Development`) | Bicep app setting (`Production`) | Bicep app setting                                         |
| AutoMapper License Key         | User Secrets                  | N/A                                | Key Vault linked var / GH Secret  | Key Vault linked var             | Pipeline `AzureAppServiceSettings@1` (from Key Vault linked var group) |

## Sales Order Saga Functions Configuration (`apps/functions-dotnet`)

No secrets — Managed Identity only. This is intentional: the Function App's system-assigned
identity is granted RBAC roles directly on Service Bus (Data Receiver on the topic) and its
storage account (Blob/Queue/Table Data Contributor), and reads nothing from Key Vault.

| Config Key                                | Local Dev                                | Azure Runtime                                                          |
| ------------------------------------------ | ----------------------------------------- | ----------------------------------------------------------------------- |
| `AzureWebJobsStorage`                       | `UseDevelopmentStorage=true` (Azurite)    | `AzureWebJobsStorage__accountName` + `__credential=managedidentity` (Bicep) |
| `DurableStorage`                            | `UseDevelopmentStorage=true` (Azurite)    | `DurableStorage__accountName` + `__credential=managedidentity` (Bicep)     |
| `ConnectionStrings:AdventureWorks` (SQL)    | `dotnet user-secrets` (`ConnectionStrings:AdventureWorks`) | `Authentication=Active Directory Managed Identity` connection string, app setting |
| `ConnectionStrings:ServiceBus`              | `local.settings.json` (`ConnectionStrings__ServiceBus`) — emulator fixed dev connection string | `ServiceBusConnection__fullyQualifiedNamespace` (Bicep, MI) — identity-based, no connection string |
| `ServiceBusSalesOrderEventsTopicName`       | `local.settings.json`                     | Bicep app setting                                                       |
| `ServiceBusSalesOrderSagaSubscriptionName`  | `local.settings.json`                     | Bicep app setting                                                       |

Both SQL and Service Bus are resolved through the shared `AdventureWorks.Connections` `IConnectionCatalog`
(`ConnectionNames.AdventureWorks` / `ConnectionNames.ServiceBus`), read from the standard `ConnectionStrings:*`
config section — same on-disk/env-var shape as `apps/api-dotnet`, just under the app-local key names above.

**SQL access is wired** (`SalesOrderSagaDbContext`, used by `CheckInventoryActivity`, `ReserveStockActivity`,
`ConfirmOrderActivity`, `ReleaseStockActivity`, `EnqueueSagaEventActivity`) — this table previously said
otherwise; that was stale. **Entra admin configuration on the real Azure SQL Server is still an open infra
follow-up** — confirm it's in place before relying on the managed-identity connection string in a real deploy
(there is no existing MI-to-SQL pattern verified against a real deploy in this repo today; the API itself uses
the `adventureworks-sql-connection-string` Key Vault secret below, not MI).

## BOM Cost Functions Configuration (`apps/functions-rust`)

No Cosmos account key anywhere, and no Cosmos emulator: with `KeyVault__VaultUri` set, the Cosmos endpoint comes from Key Vault, and the handler authenticates to Key Vault, Cosmos and SQL Server with Microsoft Entra ID (managed identity in Azure, developer login locally). Its SQL connection string holds no password: `Authentication=Active Directory Default` makes it log in with a token as a database user named after the Function App, which `infra/AZURE_FUNCTIONS_SETUP.md` explains how to create. The dev Function App `mick-adventureworks-bomcost-dev` exists (from `infra/modules/functionAppRust.bicep`) and no prod app does. The Azure Runtime column lists its settings. As of 2026-11-11 the Functions host runs with its managed identity (App Insights shows it renewing its storage lease and receiving from the Service Bus queue), but the handler's own access to SQL Server, Key Vault and Cosmos has not been exercised in Azure. Resource names per environment are in `infra/AZURE_FUNCTIONS_SETUP.md`.

| Config Key                                      | Local Dev                                          | Azure Runtime (intended)                                       |
| ----------------------------------------------- | -------------------------------------------------- | -------------------------------------------------------------- |
| `KeyVault__VaultUri`                            | `local.settings.json`                              | App setting                                                    |
| `Cosmos__Endpoint`                              | Key Vault secret `AzureCosmosDbAccountUri`         | Key Vault secret `AzureCosmosDbAccountUri`                     |
| `Cosmos__Database`                              | `local.settings.json` (`PlatformDatabases`)        | App setting (`PlatformDatabases`)                              |
| `Cosmos__Container`                             | `local.settings.json`                              | App setting (`bom-cost-results`, `-dev` or `-local`)           |
| `Cosmos__PreferredRegion`                       | `local.settings.json`                              | App setting (`West US 3`, unverified)                          |
| `ConnectionStrings__AdventureWorks` (SQL)       | `local.settings.json` (SQL login or `Authentication=Active Directory Default`) | App setting with `Authentication=Active Directory Default`: no password, a managed-identity token (needs a database user) |
| `ConnectionStrings__Redis`                      | `local.settings.json`                              | Optional; unset means in-process cache (no Redis in Azure)     |
| `ServiceBusConnection__fullyQualifiedNamespace` | `local.settings.json` (real namespace, `az login`) | App setting (identity-based, no connection string)             |
| `BomBatchQueueName`                             | `local.settings.json` (`bom-batch-requests-local`) | App setting (`bom-batch-requests` or `bom-batch-requests-dev`) |

## Notification Hub Functions Configuration (`apps/functions-node`)

`infra/functions-platform.bicep` defines the Azure resources and every setting in the Azure Runtime column. It is deployed to dev (`mick-adventureworks-notifications-dev`) but not to prod. There are no secrets to store: the app uses managed identity and no connection strings, like the other Functions apps. Locally, Aspire injects every value except the Application Insights one, which stays unset, and the Entra ones, which come from the gitignored `local.settings.json`.

| Config Key                              | Local Dev                          | Azure Runtime                                                                   |
| --------------------------------------- | ---------------------------------- | ------------------------------------------------------------------------------- |
| `AzureWebJobsStorage`                   | Aspire (Azurite)                   | `AzureWebJobsStorage__accountName` + `__credential=managedidentity`             |
| `ServiceBusConnection`                  | Aspire (Service Bus emulator)      | `ServiceBusConnection__fullyQualifiedNamespace`                                 |
| `AzureSignalRConnectionString`          | Aspire (SignalR emulator)          | `AzureSignalRConnectionString__serviceUri` + `__credential=managedidentity`     |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Unset (traces go to the host log)  | App setting                                                                     |
| `ServiceBusOrderStatusChangedTopicName` | Aspire (`order-status-changed`)    | App setting, with the `-dev` suffix in dev                                      |
| `ServiceBusInventoryLowTopicName`       | Aspire (`inventory-low`)           | App setting, with the `-dev` suffix in dev                                      |
| `ServiceBusEmployeeHiredTopicName`      | Aspire (`employee-hired`)          | App setting, with the `-dev` suffix in dev                                      |
| `ServiceBusEmployeeTerminatedTopicName` | Aspire (`employee-terminated`)     | App setting, with the `-dev` suffix in dev                                      |
| `ServiceBusProductPhotoProcessedTopicName` | Aspire (`product-photo-processed`) | App setting, with the `-dev` suffix in dev                                   |
| `ServiceBusVendorAlertTopicName`        | Aspire (`vendor-alert`)            | App setting, with the `-dev` suffix in dev                                      |
| `ServiceBusReportReadyTopicName`        | Aspire (`report-ready`)            | App setting, with the `-dev` suffix in dev                                      |
| `EntraTenantId`                         | `local.settings.json`              | App setting                                                                     |
| `EntraClientId`                         | `local.settings.json`              | App setting (the API app registration)                                          |
| `EntraRequiredScope`                    | `local.settings.json`              | App setting (`access_via_group_assignments`)                                    |

## Inventory Monitor Functions Configuration (`apps/functions-go`)

`infra/functions-platform.bicep` defines the Azure resources and every setting in the Azure Runtime column, for dev only (`mick-adventureworks-go-dev`). There are no secrets to store in Azure: the app signs in to SQL Server and Service Bus with its managed identity, and SQL needs a database user (`infra/AZURE_FUNCTIONS_SETUP.md`). Locally, Aspire injects every value.

| Config Key                                      | Local Dev                                                | Azure Runtime                                                       |
| ----------------------------------------------- | -------------------------------------------------------- | ------------------------------------------------------------------- |
| `AzureWebJobsStorage`                           | Aspire (Azurite)                                         | `AzureWebJobsStorage__accountName` + `__credential=managedidentity` |
| `ConnectionStrings__AdventureWorks` (SQL)       | AppHost user secret (`ConnectionStrings:AdventureWorks`) | App setting with `Authentication=Active Directory Managed Identity` |
| `ServiceBusConnection`                          | Aspire (Service Bus emulator)                            | Unset                                                               |
| `ServiceBusConnection__fullyQualifiedNamespace` | Unset                                                    | App setting (identity-based, no connection string)                  |
| `ServiceBusInventoryLowTopicName`               | Aspire (`inventory-low`)                                 | App setting (`inventory-low-dev`)                                   |
| `InventoryMonitorSchedule`                      | Aspire (`*/30 * * * * *`)                                | App setting (`0 */5 * * * *`)                                       |
| `APPLICATIONINSIGHTS_CONNECTION_STRING`         | Unset (logs go to the host log)                          | App setting                                                         |

## Angular Configuration (Frontend)

These values are baked into the Angular build as `__PLACEHOLDER__` tokens and replaced at deploy time by `infra/scripts/replace-tokens.sh`.

| Config Key                     | Local Dev                    | Docker                           | ADO Pipeline (Dev)                                       | ADO Pipeline (Prod) | Azure Runtime        |
| ------------------------------ | ---------------------------- | -------------------------------- | -------------------------------------------------------- | ------------------- | -------------------- |
| App Insights Connection String | `environment.development.ts` | Dummy in `environment.docker.ts` | Token replacement (`__APP_INSIGHTS_CONNECTION_STRING__`) | Token replacement   | Baked into JS bundle |
| Entra Authority                | `environment.development.ts` | N/A (no auth in Docker)          | Token replacement (`__ENTRA_AUTHORITY__`)                | Token replacement   | Baked into JS bundle |
| Entra Client ID                | `environment.development.ts` | N/A                              | Token replacement (`__ENTRA_CLIENT_ID__`)                | Token replacement   | Baked into JS bundle |
| Entra Redirect URI             | `environment.development.ts` | N/A                              | Token replacement (`__ENTRA_REDIRECT_URI__`)             | Token replacement   | Baked into JS bundle |
| Entra Post-Logout URI          | `environment.development.ts` | N/A                              | Token replacement (`__ENTRA_POST_LOGOUT_REDIRECT_URI__`) | Token replacement   | Baked into JS bundle |
| Entra API Scope                | `environment.development.ts` | N/A                              | Token replacement (`__ENTRA_API_SCOPE__`)                | Token replacement   | Baked into JS bundle |
| API Base URL                   | `environment.development.ts` | `/api`                           | Token replacement (`__API_BASE_URL__`)                   | Token replacement   | Baked into JS bundle |
| Dashboard Hub URL              | `environment.development.ts` | Not replaced                     | Token replacement (`__SIGNALR_HUB_URL__`)                | Token replacement   | Baked into JS bundle |
| Notification Hub URL           | `environment.development.ts` | N/A                              | Token replacement (`__NOTIFICATION_HUB_URL__`)           | Blank (no prod hub) | Baked into JS bundle |

## Secret Sources by Environment

| Environment         | Secret Store                                      | Access Method                                       |
| ------------------- | ------------------------------------------------- | --------------------------------------------------- |
| Local Dev           | .NET User Secrets + `environment.development.ts`  | File system (gitignored)                            |
| Docker              | Environment variables + `appsettings.Docker.json` | docker-compose `.env.docker`                        |
| ADO Pipeline        | Key Vault linked variable groups                  | Pipeline variable expansion                         |
| Azure Runtime (API) | App Service settings (migrate to Key Vault later) | App settings / connection strings on App Service    |
| Azure Runtime (Web) | N/A                                               | Values baked into JS bundle at deploy time          |

## Key Vault Secrets (`MickKeyVaultWestUS`)

| Key Vault Secret Name                                  | Value Source                          | Consumed By                     |
| ------------------------------------------------------- | ------------------------------------- | ------------------------------- |
| `adventureworks-sql-connection-string`                  | Same as App Service `DefaultConnection` | DbUp migrations (pipeline) |
| `adventureworks-aplication-insights-connection-string`  | App Service `APPLICATIONINSIGHTS_CONNECTION_STRING` | Angular token replacement |
| `adventureworks-entra-client-id`                        | Entra app registration client ID      | Angular token replacement       |
| `automapper-license-key`                                | AutoMapper license key                | .NET unit tests (build-time)    |
| `AzureCosmosDbAccountUri`                               | Cosmos account endpoint               | Beers API, BOM Cost Functions (`Cosmos__Endpoint`) |
| `AzureCosmosDbDatabaseName`                             | Cosmos database name                  | Beers API                       |
