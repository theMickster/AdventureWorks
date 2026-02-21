import { createNotificationEventHandlers } from './notification-events';

const envelope = { correlationId: 'abc-123', occurredAt: '2026-12-25T12:00:00Z' };
const hire = { ...envelope, employeeId: 291, departmentId: 7 };

function setup({ dashboard = null as object | null } = {}) {
  const notificationService = { live: vi.fn() };
  const dashboardStore = { dashboard: () => dashboard, load: vi.fn() };
  const employeeStore = { handleSignalrEmployeeLifecycleEvent: vi.fn() };
  const handlers = createNotificationEventHandlers({ notificationService, dashboardStore, employeeStore });

  return { handlers, notificationService, dashboardStore, employeeStore };
}

describe('createNotificationEventHandlers', () => {
  const orderShipped = { ...envelope, salesOrderId: 43659, customerId: 29825, status: 5 };

  it('announces an order status and reloads an open sales dashboard', () => {
    const { handlers, notificationService, dashboardStore } = setup({ dashboard: {} });

    handlers.OrderStatusChanged(orderShipped);

    expect(notificationService.live).toHaveBeenCalledExactlyOnceWith('info', 'Order 43659 is now Shipped.');
    expect(dashboardStore.load).toHaveBeenCalledOnce();
  });

  it('does not load a sales dashboard the user never opened', () => {
    const { handlers, dashboardStore } = setup();

    handlers.OrderStatusChanged(orderShipped);

    expect(dashboardStore.load).not.toHaveBeenCalled();
  });

  it('announces an unknown order status without a label', () => {
    const { handlers, notificationService } = setup();

    handlers.OrderStatusChanged({ ...orderShipped, status: 99 });

    expect(notificationService.live).toHaveBeenCalledExactlyOnceWith('info', 'Order 43659 changed status.');
  });

  it('warns about low inventory and vendor alerts', () => {
    const { handlers, notificationService } = setup();

    handlers.InventoryLow({ ...envelope, productId: 316, productName: 'Blade', quantityOnHand: 12, reorderPoint: 600 });
    handlers.VendorAlert({ ...envelope, vendorId: 1492, vendorName: 'Bike Co', reason: 'Late deliveries' });

    expect(notificationService.live.mock.calls).toEqual([
      ['warning', 'Low inventory: Blade has 12 on hand (reorder point 600).'],
      ['warning', 'Vendor alert for Bike Co: Late deliveries'],
    ]);
  });

  it('announces hires and terminations and refreshes employees for each', () => {
    const { handlers, notificationService, employeeStore } = setup();

    handlers.EmployeeHired({ ...hire, hireDate: '2026-12-25' });
    handlers.EmployeeTerminated({ ...hire, terminationDate: '2026-12-25' });

    expect(notificationService.live.mock.calls).toEqual([
      ['info', 'Employee 291 was hired.'],
      ['info', 'Employee 291 was terminated.'],
    ]);
    expect(employeeStore.handleSignalrEmployeeLifecycleEvent).toHaveBeenCalledTimes(2);
  });

  it('announces processed photos', () => {
    const { handlers, notificationService } = setup();

    handlers.ProductPhotoProcessed({ ...envelope, productId: 680, productPhotoId: 70 });

    expect(notificationService.live).toHaveBeenCalledExactlyOnceWith('info', 'A new photo for product 680 is ready.');
  });

  it('announces a ready report by name without exposing its download link', () => {
    const { handlers, notificationService } = setup();

    handlers.ReportReady({
      ...envelope,
      reportId: 'daily-sales',
      reportName: 'Daily sales',
      downloadUrl: 'https://example.com/secret',
      targetUserId: 'user-1',
    });

    expect(notificationService.live).toHaveBeenCalledExactlyOnceWith('success', 'Report ready: Daily sales.');
  });
});
