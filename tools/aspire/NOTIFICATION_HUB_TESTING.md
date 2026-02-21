# Notification Hub local testing

How to check, by hand, that an event on Service Bus reaches the signed-in user's browser as a toast. For what the hub does and why, read [`apps/functions-node/.claude/CLAUDE.md`](../../apps/functions-node/.claude/CLAUDE.md). For Aspire setup, read [`README.md`](README.md).

## One-time setup

### Entra app roles

Without a role you still connect, but you receive only `ReportReady`.

1. In the Entra portal, open **App registrations**, pick the API's app registration, then **App roles**.
2. Create any of these that do not exist yet, with **Users/Groups** as the member type. The API shares these roles (ADO story 1062), so do not add variants.

| App role     | Team events received                  |
| ------------ | ------------------------------------- |
| `Sales`      | `OrderStatusChanged`                  |
| `Buyer`      | `InventoryLow`, `VendorAlert`         |
| `HR`         | `EmployeeHired`, `EmployeeTerminated` |
| `Production` | `ProductPhotoProcessed`               |
| `Admin`      | All of the above                      |

3. Open **Enterprise applications**, pick the same app, then **Users and groups**, and assign yourself one role at a time.
4. Sign out of the Angular app and back in, so that your token carries the roles.

### Local configuration

| What               | Copy from                                                                                                                                                                 | To                                        |
| ------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------- |
| Functions settings | [`local.settings.json.example`](../../apps/functions-node/local.settings.json.example)                                                                                    | `apps/functions-node/local.settings.json` |
| Angular hub        | the `notificationHub` block of [`environment.development.example.ts`](../../apps/angular-web/apps/adventureworks-web/src/environments/environment.development.example.ts) | your `environment.development.ts`         |

The tenant ID and client ID are the ones in your `environment.development.ts`.

## Send the test events

1. Start Aspire, then start `notification-hub` from the dashboard.
2. Sign in to the Angular app, then reload the page once (see [Emulator quirk](#emulator-quirk)).
3. Find your user ID: the `x-notification-user-id` header on the `negotiate` request in the browser's network tab.
4. With the app tab visible, run:

```bash
cd tools/aspire
dotnet run send-notification-events.cs -- <your Entra object ID>
```

Toasts appear at the bottom right and disappear after 5 seconds. With `Admin` you get all seven:

| Event                   | Toast                                                     |
| ----------------------- | --------------------------------------------------------- |
| `OrderStatusChanged`    | Order 43659 is now Shipped.                               |
| `InventoryLow`          | Low inventory: Blade has 12 on hand (reorder point 600).  |
| `EmployeeHired`         | Employee 291 was hired.                                   |
| `EmployeeTerminated`    | Employee 291 was terminated.                              |
| `ProductPhotoProcessed` | A new photo for product 680 is ready.                     |
| `VendorAlert`           | Vendor alert for Australia Bike Retailer: Late deliveries |
| `ReportReady`           | Report ready: Daily sales.                                |

To check the refreshes, open the sales dashboard or the employee list before sending, and watch the network tab for the reload.

To check that a removed role stops delivery, remove the assignment, sign out and back in, and send again.

## Send an event through the API

Hire or terminate an employee with the **Lifecycle** requests in the `aw-human-resources` Postman collection, after setting its `lifecycleEmployeeId` variable. Both send an `X-Correlation-Id`, and the same value appears in the `notification-hub` logs and in the message the browser receives.

## Check dead-lettering

1. Publish a message that breaks its contract, such as `{}`, to one of the topics.
2. In the `notification-hub` logs, expect three `delivery N of 3 failed` errors, then `notification.deadlettered=1`.
3. Run **Run dead-letter monitor** in the Postman collection instead of waiting for the 10-minute timer. Expect one `notification.dlq.depth` entry per event, and a warning when the queues hold 5 or more messages in total.

## Postman

Import the collection and the example environment from [`apps/functions-node/postman/`](../../apps/functions-node/postman/), fill in the environment, get a token from the collection's **Authorization** tab, and run the collection. `userObjectId` is the same user ID as above.

## Emulator quirk

The SignalR emulator loses a group membership added before any client has connected since the emulator started. After starting Aspire, reload the app once so that your team memberships are set again. Not checked against the real Azure service.

## When no toast appears

1. In the Aspire dashboard, open the `notification-hub` logs. Each event logs `handed to the SignalR output`. No entry means the message did not reach the function.
2. In the browser, open the WebSocket to the SignalR emulator and watch its **Messages** tab while you resend. A message without a toast points to Angular. No message points to the user ID or the roles.
