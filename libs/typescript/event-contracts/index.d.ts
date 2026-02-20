/**
 * Fields every domain event carries. Payloads are camelCase JSON, so .NET publishers must serialize with
 * `JsonSerializerDefaults.Web`; the default options write PascalCase.
 */
export interface DomainEvent {
  correlationId: string;
  /** ISO 8601 timestamp. */
  occurredAt: string;
}

export interface OrderStatusChangedEvent extends DomainEvent {
  salesOrderId: number;
  customerId: number;
  /** `Sales.SalesOrderHeader.Status`, for example 5 for shipped. */
  status: number;
}

export interface InventoryLowEvent extends DomainEvent {
  productId: number;
  productName: string;
  quantityOnHand: number;
  reorderPoint: number;
}

export interface EmployeeHiredEvent extends DomainEvent {
  employeeId: number;
  departmentId: number;
  /** ISO 8601 date. */
  hireDate: string;
}

export interface EmployeeTerminatedEvent extends DomainEvent {
  employeeId: number;
  departmentId: number;
  /** ISO 8601 date. */
  terminationDate: string;
}

export interface ProductPhotoProcessedEvent extends DomainEvent {
  productId: number;
  productPhotoId: number;
}

export interface VendorAlertEvent extends DomainEvent {
  vendorId: number;
  vendorName: string;
  reason: string;
}

export interface ReportReadyEvent extends DomainEvent {
  reportId: string;
  reportName: string;
  downloadUrl: string;
  /** Entra object ID (`oid`) of the only user who may be told about the report. */
  targetUserId: string;
}

/** Maps each event name to its payload. */
export interface EventPayloads {
  OrderStatusChanged: OrderStatusChangedEvent;
  InventoryLow: InventoryLowEvent;
  EmployeeHired: EmployeeHiredEvent;
  EmployeeTerminated: EmployeeTerminatedEvent;
  ProductPhotoProcessed: ProductPhotoProcessedEvent;
  VendorAlert: VendorAlertEvent;
  ReportReady: ReportReadyEvent;
}

export type EventName = keyof EventPayloads;
