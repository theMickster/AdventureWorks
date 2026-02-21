import { app, InvocationContext } from '@azure/functions';
import type { EventName } from '@adventureworks/event-contracts';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { eventDefinitions } from '../src/events.js';
import {
  createHandler,
  registerNotificationFunctions,
  signalROutput,
  SUBSCRIPTION_NAME,
} from '../src/notifications.js';
import { samples } from './samples.js';

function createContext(triggerMetadata: Record<string, unknown> = { deliveryCount: 1 }) {
  const logHandler = vi.fn();
  return { context: new InvocationContext({ logHandler, triggerMetadata }), logHandler };
}

afterEach(() => vi.restoreAllMocks());

describe('registerNotificationFunctions', () => {
  it('registers one topic trigger with a SignalR output for each of the 7 events', () => {
    const serviceBusTopic = vi.spyOn(app, 'serviceBusTopic').mockImplementation(() => undefined);

    registerNotificationFunctions();

    expect(serviceBusTopic.mock.calls.map(([name]) => name)).toEqual([
      'OrderStatusChanged',
      'InventoryLow',
      'EmployeeHired',
      'EmployeeTerminated',
      'ProductPhotoProcessed',
      'VendorAlert',
      'ReportReady',
    ]);
    for (const [name, options] of serviceBusTopic.mock.calls) {
      expect(options).toMatchObject({
        connection: 'ServiceBusConnection',
        topicName: `%ServiceBus${name}TopicName%`,
        subscriptionName: SUBSCRIPTION_NAME,
        extraOutputs: [signalROutput],
      });
    }
  });
});

describe('createHandler', () => {
  it.each<[EventName, string]>([
    ['OrderStatusChanged', 'sales-team'],
    ['InventoryLow', 'purchasing-team'],
    ['EmployeeHired', 'hr-team'],
    ['EmployeeTerminated', 'hr-team'],
    ['ProductPhotoProcessed', 'production-team'],
    ['VendorAlert', 'purchasing-team'],
  ])('sends %s to the %s group', async (name, groupName) => {
    const { context } = createContext();

    await createHandler(name)(samples[name], context);

    expect(context.extraOutputs.get(signalROutput)).toEqual({ groupName, target: name, arguments: [samples[name]] });
  });

  it('sends ReportReady only to the target user', async () => {
    const { context } = createContext();

    await createHandler('ReportReady')(samples.ReportReady, context);

    expect(context.extraOutputs.get(signalROutput)).toEqual({
      userId: 'user-1',
      target: 'ReportReady',
      arguments: [samples.ReportReady],
    });
  });

  it.each(Object.keys(eventDefinitions) as EventName[])('logs the correlation ID for %s', async (name) => {
    const { context, logHandler } = createContext();

    await createHandler(name)(samples[name], context);

    expect(logHandler).toHaveBeenCalledWith('information', `${name} handed to the SignalR output.`, {
      correlationId: 'abc-123',
      eventType: name,
    });
  });

  it('throws on an invalid message and sends nothing', () => {
    const { context } = createContext();

    expect(() => createHandler('InventoryLow')({}, context)).toThrow('InventoryLow message');
    expect(context.extraOutputs.get(signalROutput)).toBeUndefined();
  });

  it('counts one sent message with its event type and correlation ID', async () => {
    const { context, logHandler } = createContext();

    await createHandler('InventoryLow')(samples.InventoryLow, context);

    expect(logHandler).toHaveBeenCalledWith('information', 'notification.signalr.sent=1', {
      correlationId: 'abc-123',
      eventType: 'InventoryLow',
    });
  });

  describe('when a delivery fails', () => {
    const invalid = { ...samples.InventoryLow, productId: 'x' };
    const properties = { correlationId: 'abc-123', eventType: 'InventoryLow' };

    it.each([
      { deliveryCount: 1, deadLettered: false },
      { deliveryCount: 2, deadLettered: false },
      { deliveryCount: 3, deadLettered: true },
    ])('logs it and rethrows on delivery $deliveryCount', ({ deliveryCount, deadLettered }) => {
      const { context, logHandler } = createContext({ deliveryCount });

      expect(() => createHandler('InventoryLow')(invalid, context)).toThrow('productId');

      expect(logHandler).toHaveBeenCalledWith(
        'error',
        `InventoryLow delivery ${deliveryCount} of 3 failed: InventoryLow message has missing or invalid fields: productId.`,
        properties,
      );
      const metrics = logHandler.mock.calls.filter(([, message]) => message === 'notification.deadlettered=1');
      expect(metrics).toEqual(deadLettered ? [['information', 'notification.deadlettered=1', properties]] : []);
    });

    it.each([
      { metadata: { deliveryCount: 1, correlationId: 'from-message' }, expected: 'from-message' },
      { metadata: { deliveryCount: 1 }, expected: 'unknown' },
    ])('traces a body without a correlation ID as $expected', ({ metadata, expected }) => {
      const { context, logHandler } = createContext(metadata);

      expect(() => createHandler('InventoryLow')('not json', context)).toThrow();

      expect(logHandler).toHaveBeenCalledWith('error', expect.any(String), {
        correlationId: expected,
        eventType: 'InventoryLow',
      });
    });
  });
});
