import type { EventPayloads } from '@adventureworks/event-contracts';

const envelope = { correlationId: 'abc-123', occurredAt: '2026-12-25T12:00:00Z' };

export const samples: EventPayloads = {
  OrderStatusChanged: { ...envelope, salesOrderId: 43659, customerId: 29825, status: 5 },
  InventoryLow: { ...envelope, productId: 316, productName: 'Blade', quantityOnHand: 12, reorderPoint: 600 },
  EmployeeHired: { ...envelope, employeeId: 291, departmentId: 7, hireDate: '2026-12-25' },
  EmployeeTerminated: { ...envelope, employeeId: 291, departmentId: 7, terminationDate: '2026-12-25' },
  ProductPhotoProcessed: { ...envelope, productId: 680, productPhotoId: 70 },
  VendorAlert: { ...envelope, vendorId: 1492, vendorName: 'Australia Bike Retailer', reason: 'Late deliveries' },
  ReportReady: {
    ...envelope,
    reportId: 'daily-sales',
    reportName: 'Daily sales',
    downloadUrl: 'https://example.com/daily-sales.xlsx',
    targetUserId: 'user-1',
  },
};
