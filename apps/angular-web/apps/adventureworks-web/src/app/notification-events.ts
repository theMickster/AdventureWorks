import type { EventName, EventPayloads } from '@adventureworks/event-contracts';
import { SALES_ORDER_STATUSES } from '@adventureworks-web/sales/data-access';
import type { NotificationService } from '@adventureworks-web/shared/util';

export interface NotificationEventDependencies {
  notificationService: Pick<NotificationService, 'live'>;
  dashboardStore: { dashboard: () => unknown; load: () => void };
  employeeStore: { handleSignalrEmployeeLifecycleEvent: () => void };
}

export type NotificationEventHandlers = { [N in EventName]: (event: EventPayloads[N]) => void };

/** One handler per Notification Hub event, so a new event in the contract fails the build until it is handled. */
export function createNotificationEventHandlers({
  notificationService,
  dashboardStore,
  employeeStore,
}: NotificationEventDependencies): NotificationEventHandlers {
  return {
    OrderStatusChanged: ({ salesOrderId, status }) => {
      const label = SALES_ORDER_STATUSES.find((known) => known.value === status)?.label;
      notificationService.live(
        'info',
        label ? `Order ${salesOrderId} is now ${label}.` : `Order ${salesOrderId} changed status.`,
      );
      // Only refresh a dashboard the user has already opened.
      if (dashboardStore.dashboard()) {
        dashboardStore.load();
      }
    },
    InventoryLow: ({ productName, quantityOnHand, reorderPoint }) =>
      notificationService.live(
        'warning',
        `Low inventory: ${productName} has ${quantityOnHand} on hand (reorder point ${reorderPoint}).`,
      ),
    VendorAlert: ({ vendorName, reason }) =>
      notificationService.live('warning', `Vendor alert for ${vendorName}: ${reason}`),
    EmployeeHired: ({ employeeId }) => {
      notificationService.live('info', `Employee ${employeeId} was hired.`);
      employeeStore.handleSignalrEmployeeLifecycleEvent();
    },
    EmployeeTerminated: ({ employeeId }) => {
      notificationService.live('info', `Employee ${employeeId} was terminated.`);
      employeeStore.handleSignalrEmployeeLifecycleEvent();
    },
    ProductPhotoProcessed: ({ productId }) =>
      notificationService.live('info', `A new photo for product ${productId} is ready.`),
    ReportReady: ({ reportName }) => notificationService.live('success', `Report ready: ${reportName}.`),
  };
}
