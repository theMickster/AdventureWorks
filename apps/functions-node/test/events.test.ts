import type { EventName, OrderStatusChangedEvent } from '@adventureworks/event-contracts';
import { describe, expect, it } from 'vitest';
import { eventDefinitions, parseEvent } from '../src/events.js';
import { samples } from './samples.js';

describe('event contracts', () => {
  it('reject a payload that does not match the interface at compile time', () => {
    // @ts-expect-error status must be a number; `pnpm run typecheck` fails if the contract stops enforcing it
    const event: OrderStatusChangedEvent = { ...samples.OrderStatusChanged, status: 'Shipped' };

    expect(() => parseEvent('OrderStatusChanged', event)).toThrow('invalid fields: status.');
  });
});

describe('parseEvent', () => {
  it.each(Object.keys(eventDefinitions) as EventName[])('accepts a valid %s message', (name) => {
    expect(parseEvent(name, samples[name])).toEqual(samples[name]);
  });

  it('drops fields that are not in the contract', () => {
    expect(parseEvent('InventoryLow', { ...samples.InventoryLow, extra: 'x' })).toEqual(samples.InventoryLow);
  });

  it.each([null, undefined, 'text', 42, [samples.InventoryLow]])('rejects a body that is not an object: %j', (body) => {
    expect(() => parseEvent('InventoryLow', body)).toThrow('not a JSON object');
  });

  it('rejects a blank correlation ID', () => {
    expect(() => parseEvent('InventoryLow', { ...samples.InventoryLow, correlationId: '' })).toThrow('correlationId');
  });

  it('rejects PascalCase payloads', () => {
    expect(() => parseEvent('VendorAlert', { VendorId: 1492 })).toThrow('correlationId, occurredAt, vendorId');
  });

  it('leaves payload values out of the error', () => {
    const body = { ...samples.ReportReady, reportId: 7 };

    expect(() => parseEvent('ReportReady', body)).toThrow(
      new Error('ReportReady message has missing or invalid fields: reportId.'),
    );
  });
});
