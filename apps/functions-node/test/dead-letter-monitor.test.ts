import { InvocationContext, type Timer } from '@azure/functions';
import type { ServiceBusClient } from '@azure/service-bus';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createDeadLetterMonitor } from '../src/dead-letter-monitor.js';
import { eventDefinitions } from '../src/events.js';

const timer = {} as Timer;

/** A client whose dead-letter queues return the given batch sizes in order, then nothing. */
function createClient(batchesByTopic: Record<string, number[]>) {
  const close = vi.fn();
  const createReceiver = vi.fn((topic: string) => {
    const batches = [...(batchesByTopic[topic] ?? [])];
    return { peekMessages: () => Promise.resolve(Array.from({ length: batches.shift() ?? 0 })) };
  });
  return { client: { createReceiver, close } as unknown as ServiceBusClient, close, createReceiver };
}

async function run(client: ServiceBusClient) {
  const logHandler = vi.fn();
  await createDeadLetterMonitor(() => client)(timer, new InvocationContext({ logHandler }));
  return logHandler;
}

const warnings = (logHandler: ReturnType<typeof vi.fn>) =>
  logHandler.mock.calls.filter(([level]) => level === 'warning');

beforeEach(() => {
  for (const [name, { topicSetting }] of Object.entries(eventDefinitions)) {
    vi.stubEnv(topicSetting, name);
  }
});

afterEach(() => vi.unstubAllEnvs());

describe('dead-letter monitor', () => {
  it('warns when the queues hold 5 messages between them', async () => {
    const { client, createReceiver } = createClient({ InventoryLow: [2], VendorAlert: [3] });

    const logHandler = await run(client);

    expect(warnings(logHandler)).toEqual([
      [
        'warning',
        '5 messages are in the dead-letter queues.',
        expect.objectContaining({ eventType: 'DeadLetterMonitor' }),
      ],
    ]);
    expect(createReceiver).toHaveBeenCalledWith('InventoryLow', 'notification-hub', { subQueueType: 'deadLetter' });
  });

  it('records each depth without warning below 5', async () => {
    const { client } = createClient({ InventoryLow: [4] });

    const logHandler = await run(client);

    expect(warnings(logHandler)).toEqual([]);
    expect(logHandler).toHaveBeenCalledTimes(7);
    expect(logHandler).toHaveBeenCalledWith('information', 'notification.dlq.depth=4', { eventType: 'InventoryLow' });
    expect(logHandler).toHaveBeenCalledWith('information', 'notification.dlq.depth=0', { eventType: 'VendorAlert' });
  });

  it('keeps peeking after a partial batch', async () => {
    const { client } = createClient({ InventoryLow: [3, 1, 2] });

    const logHandler = await run(client);

    expect(logHandler).toHaveBeenCalledWith('information', 'notification.dlq.depth=6', { eventType: 'InventoryLow' });
  });

  it('closes the connection when a queue cannot be read', async () => {
    const { client, close, createReceiver } = createClient({});
    createReceiver.mockReturnValueOnce({ peekMessages: () => Promise.reject(new Error('no access')) });

    await expect(run(client)).rejects.toThrow('no access');

    expect(close).toHaveBeenCalledOnce();
  });
});
