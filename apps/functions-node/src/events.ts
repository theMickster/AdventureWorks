import type { DomainEvent, EventName, EventPayloads } from '@adventureworks/event-contracts';
import { TEAM_GROUPS, type TeamGroup } from './teams.js';

type FieldType<V> = V extends string ? 'string' : V extends number ? 'number' : never;

/** Lists every payload field with its JSON type, so adding a field to a contract breaks the build until it is here. */
type FieldTypes<E extends DomainEvent> = { [K in Exclude<keyof E, keyof DomainEvent>]: FieldType<E[K]> };

export type Audience = { groupName: TeamGroup } | { userId: string };

export interface EventDefinition<E extends DomainEvent> {
  /** App setting that holds the topic name, which differs per environment. */
  topicSetting: string;
  fields: FieldTypes<E>;
  audience: (event: E) => Audience;
}

const SALES_TEAM: Audience = { groupName: TEAM_GROUPS.Sales };
const PURCHASING_TEAM: Audience = { groupName: TEAM_GROUPS.Buyer };
const HR_TEAM: Audience = { groupName: TEAM_GROUPS.HR };
const PRODUCTION_TEAM: Audience = { groupName: TEAM_GROUPS.Production };

export const eventDefinitions: { [N in EventName]: EventDefinition<EventPayloads[N]> } = {
  OrderStatusChanged: {
    topicSetting: 'ServiceBusOrderStatusChangedTopicName',
    fields: { salesOrderId: 'number', customerId: 'number', status: 'number' },
    audience: () => SALES_TEAM,
  },
  InventoryLow: {
    topicSetting: 'ServiceBusInventoryLowTopicName',
    fields: { productId: 'number', productName: 'string', quantityOnHand: 'number', reorderPoint: 'number' },
    audience: () => PURCHASING_TEAM,
  },
  EmployeeHired: {
    topicSetting: 'ServiceBusEmployeeHiredTopicName',
    fields: { employeeId: 'number', departmentId: 'number', hireDate: 'string' },
    audience: () => HR_TEAM,
  },
  EmployeeTerminated: {
    topicSetting: 'ServiceBusEmployeeTerminatedTopicName',
    fields: { employeeId: 'number', departmentId: 'number', terminationDate: 'string' },
    audience: () => HR_TEAM,
  },
  ProductPhotoProcessed: {
    topicSetting: 'ServiceBusProductPhotoProcessedTopicName',
    fields: { productId: 'number', productPhotoId: 'number' },
    audience: () => PRODUCTION_TEAM,
  },
  VendorAlert: {
    topicSetting: 'ServiceBusVendorAlertTopicName',
    fields: { vendorId: 'number', vendorName: 'string', reason: 'string' },
    audience: () => PURCHASING_TEAM,
  },
  ReportReady: {
    topicSetting: 'ServiceBusReportReadyTopicName',
    fields: { reportId: 'string', reportName: 'string', downloadUrl: 'string', targetUserId: 'string' },
    // The payload holds a download link, so it must never go to a group.
    audience: (event) => ({ userId: event.targetUserId }),
  },
};

const envelopeFields = { correlationId: 'string', occurredAt: 'string' } as const;

/**
 * Checks a Service Bus message body against its contract and returns only the contract's fields.
 * @throws when a field is missing, blank, or the wrong type. The error names the fields but never their values.
 */
export function parseEvent<N extends EventName>(name: N, body: unknown): EventPayloads[N] {
  if (typeof body !== 'object' || body === null || Array.isArray(body)) {
    throw new Error(`${name} message body is not a JSON object.`);
  }

  const source = body as Record<string, unknown>;
  const fields: Record<string, string> = { ...envelopeFields, ...eventDefinitions[name].fields };
  const invalid = Object.keys(fields).filter((key) => typeof source[key] !== fields[key] || source[key] === '');
  if (invalid.length > 0) {
    throw new Error(`${name} message has missing or invalid fields: ${invalid.join(', ')}.`);
  }

  return Object.fromEntries(Object.keys(fields).map((key) => [key, source[key]])) as unknown as EventPayloads[N];
}
