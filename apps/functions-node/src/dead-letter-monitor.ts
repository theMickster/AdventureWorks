import type { EventName } from '@adventureworks/event-contracts';
import { app, type InvocationContext, type TimerHandler } from '@azure/functions';
import { DefaultAzureCredential } from '@azure/identity';
import { ServiceBusClient } from '@azure/service-bus';
import { eventDefinitions } from './events.js';
import { SUBSCRIPTION_NAME } from './notifications.js';
import { logTrace, trackMetric } from './telemetry.js';

/** Total messages across every dead-letter queue that triggers the warning. */
export const ALERT_THRESHOLD = 5;

const EVERY_TEN_MINUTES = '0 */10 * * * *';
const PEEK_BATCH_SIZE = 250;
/** Stops counting here, so a very full queue cannot make the timer download all of it. */
const MAX_COUNTED = 1000;

/** Uses the same settings as the triggers: a connection string locally, managed identity in Azure. */
function createClient(): ServiceBusClient {
  const connectionString = process.env.ServiceBusConnection;
  if (connectionString) {
    return new ServiceBusClient(connectionString);
  }

  const namespace = process.env.ServiceBusConnection__fullyQualifiedNamespace;
  if (!namespace) {
    throw new Error('The ServiceBusConnection app setting is missing.');
  }

  return new ServiceBusClient(namespace, new DefaultAzureCredential());
}

/** Counts dead-lettered messages by peeking, which needs only the Data Receiver role and leaves them in place. */
async function countDeadLetters(client: ServiceBusClient, eventType: EventName): Promise<number> {
  const { topicSetting } = eventDefinitions[eventType];
  const topic = process.env[topicSetting];
  if (!topic) {
    throw new Error(`The ${topicSetting} app setting is missing.`);
  }

  const receiver = client.createReceiver(topic, SUBSCRIPTION_NAME, { subQueueType: 'deadLetter' });
  let count = 0;
  let batchSize: number;
  do {
    // Each call continues after the last message peeked, and may return fewer than requested before the end.
    batchSize = (await receiver.peekMessages(PEEK_BATCH_SIZE)).length;
    count += batchSize;
  } while (batchSize > 0 && count < MAX_COUNTED);

  return count;
}

/** Builds the timer handler that records the depth of every dead-letter queue and warns when they fill up. */
export function createDeadLetterMonitor(connect: () => ServiceBusClient = createClient): TimerHandler {
  return async (_timer, context: InvocationContext) => {
    const client = connect();
    try {
      const depths = await Promise.all(
        (Object.keys(eventDefinitions) as EventName[]).map(async (eventType) => {
          const depth = await countDeadLetters(client, eventType);
          trackMetric(context, 'notification.dlq.depth', depth, { eventType });
          return depth;
        }),
      );

      const total = depths.reduce((sum, depth) => sum + depth, 0);
      if (total >= ALERT_THRESHOLD) {
        logTrace(
          context,
          `${total} messages are in the dead-letter queues.`,
          { correlationId: context.invocationId, eventType: 'DeadLetterMonitor' },
          'Warning',
        );
      }
    } finally {
      await client.close();
    }
  };
}

export function registerDeadLetterMonitor(): void {
  app.timer('DeadLetterMonitor', { schedule: EVERY_TEN_MINUTES, handler: createDeadLetterMonitor() });
}
