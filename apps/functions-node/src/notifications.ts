import { app, output, type ServiceBusTopicHandler } from '@azure/functions';
import type { EventName } from '@adventureworks/event-contracts';
import { eventDefinitions, parseEvent } from './events.js';
import { logTrace } from './telemetry.js';

export const SUBSCRIPTION_NAME = 'notification-hub';
export const HUB_NAME = 'notifications';

export const signalROutput = output.generic({
  type: 'signalR',
  name: 'signalRMessage',
  hubName: HUB_NAME,
  connection: 'AzureSignalRConnectionString',
});

/** Builds the handler that validates one event type and pushes it to that event's SignalR audience. */
export function createHandler<N extends EventName>(name: N): ServiceBusTopicHandler {
  return (message, context) => {
    const event = parseEvent(name, message);
    const audience = eventDefinitions[name].audience(event);

    context.extraOutputs.set(signalROutput, { ...audience, target: name, arguments: [event] });
    logTrace(context, `${name} handed to the SignalR output.`, { correlationId: event.correlationId, eventType: name });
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
