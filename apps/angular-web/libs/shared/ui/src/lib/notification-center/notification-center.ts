import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { NotificationService } from '@adventureworks-web/shared/util';
import { NOTIFICATION_ICON_CLASSES } from '../notification-icon-classes';

/** Header bell with an unread count. Opens a panel listing the live events received since the page loaded. */
@Component({
  selector: 'aw-notification-center',
  imports: [DatePipe],
  templateUrl: './notification-center.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationCenterComponent {
  protected readonly notificationService = inject(NotificationService);
  protected readonly iconClasses = NOTIFICATION_ICON_CLASSES;

  protected readonly triggerLabel = computed(() => {
    const unread = this.notificationService.unreadCount();
    return unread > 0 ? `Notifications, ${unread} unread` : 'Notifications';
  });
}
