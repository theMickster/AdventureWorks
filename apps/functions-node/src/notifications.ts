import { app, output, type InvocationContext, type ServiceBusTopicHandler } from '@azure/functions';
import type { EventName } from '@adventureworks/event-contracts';
import { eventDefinitions, parseEvent } from './events.js';
import { logTrace, trackMetric } from './telemetry.js';

export const SUBSCRIPTION_NAME = 'notification-hub';
export const HUB_NAME = 'notifications';

/** Must match `maxDeliveryCount` on every `notification-hub` subscription: Service Bus does the dead-lettering. */
export const MAX_DELIVERY_COUNT = 3;

export const signalROutput = output.generic({
  type: 'signalR',
  name: 'signalRMessage',
  hubName: HUB_NAME,
  connection: 'AzureSignalRConnectionString',
});

/** Finds the ID for a message that may have failed validation, so a failure can still be traced to its request. */
function findCorrelationId(message: unknown, context: InvocationContext): string {
  const fromBody = (message as { correlationId?: unknown } | null | undefined)?.correlationId;
  const candidates = [fromBody, context.triggerMetadata?.correlationId];

  return candidates.find((id): id is string => typeof id === 'string' && id !== '') ?? 'unknown';
}

/** Records a failed delivery, and the dead-lettering that follows when it was the last one. */
function recordFailure(eventType: EventName, message: unknown, context: InvocationContext, error: unknown): void {
  const correlationId = findCorrelationId(message, context);
  const deliveryCount = Number(context.triggerMetadata?.deliveryCount);
  const reason = error instanceof Error ? error.message : String(error);

  logTrace(
    context,
    `${eventType} delivery ${deliveryCount} of ${MAX_DELIVERY_COUNT} failed: ${reason}`,
    { correlationId, eventType },
    'Error',
  );
  if (deliveryCount >= MAX_DELIVERY_COUNT) {
    trackMetric(context, 'notification.deadlettered', 1, { eventType, correlationId });
  }
}

/** Builds the handler that validates one event type and pushes it to that event's SignalR audience. */
export function createHandler<N extends EventName>(name: N): ServiceBusTopicHandler {
  return (message, context) => {
    try {
      const event = parseEvent(name, message);
      const audience = eventDefinitions[name].audience(event);
      const properties = { correlationId: event.correlationId, eventType: name };

      context.extraOutputs.set(signalROutput, { ...audience, target: name, arguments: [event] });
      logTrace(context, `${name} handed to the SignalR output.`, properties);
      // The host sends the output after this handler returns, so a failed send is retried and counted again.
      trackMetric(context, 'notification.signalr.sent', 1, properties);
    } catch (error: unknown) {
      recordFailure(name, message, context, error);
      throw error;
    }
  };
}

export function registerNotificationFunctions(): void {
  for (const name of Object.keys(eventDefinitions) as EventName[]) {
    app.serviceBusTopic(name, {
      connection: 'ServiceBusConnection',
      topicName: `%${eventDefinitions[name].topicSetting}%`,
      subscriptionName: SUBSCRIPTION_NAME,
      extraOutputs: [signalROutput],
      handler: createHandler(name),
    });
  }
}
