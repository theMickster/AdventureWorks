# AdventureWorks Notification Hub Functions

TypeScript Azure Functions app (Feature 613). Seven Service Bus topic triggers validate a domain event and push it to Azure SignalR, `POST /api/negotiate` connects browsers to it, and a timer watches the dead-letter queues. This file lists only what the code cannot tell you.

- **Adding an event:** start with the payload in `libs/typescript/event-contracts/index.d.ts`. The type check then fails until `src/events.ts` and `test/samples.ts` cover it. Add its topic to `tools/aspire/AdventureWorks.AppHost/AppHost.cs` and `infra/functions-platform.bicep` by hand; nothing checks those.
- **Contracts are types only:** the package has no build step and no runtime code, so import it with `import type` and keep it in `devDependencies`. Angular uses the same package.
- **Payloads are camelCase:** .NET publishers must serialize with `JsonSerializerDefaults.Web`. The saga's publisher uses the default options, which write PascalCase, and `parseEvent` rejects that. The API publishes `EmployeeHired` and `EmployeeTerminated`; no service publishes the other five yet.
- **Triggers are registered in code** (`app.serviceBusTopic`, Node programming model v4). There are no `function.json` files.
- **Topics:** one per event with a `notification-hub` subscription on each. Names come from the `ServiceBus<Event>TopicName` settings because they carry the environment suffix.
- **`ReportReady` goes to one user, never a group:** its payload holds a download link.
- **Invalid messages throw** so that Service Bus retries and then dead-letters them. Error text names the bad fields but never their values.
- **Service Bus does the dead-lettering**, on the third delivery. Every `notification-hub` subscription must set a max delivery count of 3 to match `MAX_DELIVERY_COUNT`; nothing checks that. Do not settle messages in code: the message would complete before the host sends the SignalR output, so a failed send would lose it.
- **Metrics do not see a failed SignalR send**, because it happens after the handler returns. `notification.signalr.sent` counts messages handed to the output, once per delivery, and `notification.deadlettered` counts only failures inside the handler. `notification.dlq.depth` covers every cause.
- **SignalR:** serverless mode, hub `notifications`. It is separate from the API's in-process `DashboardHub`.
- **Negotiate:** the handler verifies the Entra token itself (`src/auth.ts`), so it is `authLevel: 'anonymous'`. The `signalRConnectionInfo` binding can only take the user ID from the request, so the client sends it in `x-notification-user-id` and the handler refuses any value other than the token's `oid`. Keep that check: without it one user can receive another's messages. A request without the header gets an empty 500 from the host before the handler runs.
- **Team groups** come from the Entra app roles in `src/teams.ts`. `Admin` joins every team. Every negotiate adds the user's teams and removes the others, because membership belongs to the user and outlives a connection.
- **Telemetry:** use `logTrace`, not `context.log`, for anything that needs a correlation ID; `context.log` cannot attach it as a queryable property.
- **App Insights SDK:** it rewrites `http://` ingestion endpoints to `https://`, so a local fake endpoint must use TLS.
- **`overrides` in `package.json`** pins a patched `@opentelemetry/instrumentation-http` (GHSA-3v2p-hm54-8qcq). Remove it once `@azure/monitor-opentelemetry` depends on 0.222.0 or later.
- **Local run and manual testing:** `tools/aspire/NOTIFICATION_HUB_TESTING.md`, including a SignalR emulator quirk that can drop team messages.
- **Checks:** `pnpm run lint`, `pnpm run format:check`, `pnpm run typecheck`, `pnpm test`, `pnpm run build`. Vitest does not type-check, so `pnpm test` alone misses contract errors.
- **Azure:** dev runs as `mick-adventureworks-notifications-dev`, created by `infra/functions-platform.bicep`; there is no prod app. The pipeline deploys the code there on every push to `main` (stage `DeployDevNotificationHub`). Managed-identity access to Service Bus, SignalR and storage works there, but a browser connection has not been tested.
