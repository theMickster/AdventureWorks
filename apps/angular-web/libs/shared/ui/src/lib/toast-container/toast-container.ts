import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NotificationService, NotificationType } from '@adventureworks-web/shared/util';
import { NOTIFICATION_ICON_CLASSES } from '../notification-icon-classes';

/** Maps notification types to DaisyUI alert classes. */
const ALERT_CLASS_MAP: Record<NotificationType, string> = {
  success: 'alert-success',
  error: 'alert-error',
  warning: 'alert-warning',
  info: 'alert-info',
};

/** Renders toast notifications from NotificationService in the bottom-right corner. */
@Component({
  selector: 'aw-toast-container',
  templateUrl: './toast-container.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ToastContainerComponent {
  protected readonly notificationService = inject(NotificationService);

  protected alertClass(type: NotificationType): string {
    return ALERT_CLASS_MAP[type];
  }

  protected iconClass(type: NotificationType): string {
    return NOTIFICATION_ICON_CLASSES[type];
  }
}
