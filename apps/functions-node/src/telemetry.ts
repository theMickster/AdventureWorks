import type { InvocationContext } from '@azure/functions';
import appInsights from 'applicationinsights';

export const CLOUD_ROLE_NAME = 'AdventureWorks.NotificationHub';

/** Starts Application Insights when a connection string is configured; local runs work without one. */
export function startTelemetry(): void {
  if (!process.env.APPLICATIONINSIGHTS_CONNECTION_STRING) {
    return;
  }

  // The SDK takes its cloud role name from the OpenTelemetry service name.
  process.env.OTEL_SERVICE_NAME = CLOUD_ROLE_NAME;
  appInsights.setup().start();
}

/**
 * Writes one trace. The SDK is used when it is running because `context.log` cannot attach the correlation ID as a
 * queryable property. Only one of the two is written, so Application Insights never stores the trace twice.
 */
export function logTrace(
  context: InvocationContext,
  message: string,
  properties: { correlationId: string; eventType: string },
): void {
  if (appInsights.defaultClient) {
    appInsights.defaultClient.trackTrace({ message, properties });
    return;
  }

  context.log(message, properties);
}
