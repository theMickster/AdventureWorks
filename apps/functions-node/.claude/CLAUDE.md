# AdventureWorks Notification Hub Functions

TypeScript Azure Functions app (Feature 613). Seven Service Bus topic triggers validate a domain event and push it to Azure SignalR. This file lists only what the code cannot tell you.

- **Adding an event:** start with the payload in `libs/typescript/event-contracts/index.d.ts`. The type check then fails until `src/events.ts` and `test/samples.ts` cover it. Add its topic to `tools/aspire/AdventureWorks.AppHost/AppHost.cs` by hand; nothing checks that one.
- **Contracts are types only:** the package has no build step and no runtime code, so import it with `import type` and keep it in `devDependencies`. Angular uses the same package.
- **Payloads are camelCase:** .NET publishers must serialize with `JsonSerializerDefaults.Web`. The saga's publisher uses the default options, which write PascalCase, and `parseEvent` rejects that. No service publishes these seven events yet.
- **Triggers are registered in code** (`app.serviceBusTopic`, Node programming model v4). There are no `function.json` files.
- **Topics:** one per event with a `notification-hub` subscription on each. Names come from the `ServiceBus<Event>TopicName` settings because they carry the environment suffix.
- **`ReportReady` goes to one user, never a group:** its payload holds a download link.
- **Invalid messages throw** so that Service Bus retries and then dead-letters them. Error text names the bad fields but never their values.
- **SignalR:** serverless mode, hub `notifications`. It is separate from the API's in-process `DashboardHub`. There is no negotiate endpoint yet (story 828), so browsers cannot connect.
- **Telemetry:** use `logTrace`, not `context.log`, for anything that needs a correlation ID; `context.log` cannot attach it as a queryable property.
- **App Insights SDK:** it rewrites `http://` ingestion endpoints to `https://`, so a local fake endpoint must use TLS.
- **`overrides` in `package.json`** pins a patched `@opentelemetry/instrumentation-http` (GHSA-3v2p-hm54-8qcq). Remove it once `@azure/monitor-opentelemetry` depends on 0.222.0 or later.
- **Local run:** use Aspire (`tools/aspire/README.md`) and start `notification-hub` from the dashboard.
- **Checks:** `npm run lint`, `npm run format:check`, `npm run typecheck`, `npm test`, `npm run build`. Vitest does not type-check, so `npm test` alone misses contract errors.
- **Unverified:** nothing is deployed. The Function App, topics and SignalR service do not exist in Azure, and managed-identity access has not been exercised.
