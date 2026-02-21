import type { NotificationType } from '@adventureworks-web/shared/util';

/** Maps notification types to Font Awesome icon classes. */
export const NOTIFICATION_ICON_CLASSES: Record<NotificationType, string> = {
  success: 'fa-solid fa-circle-check',
  error: 'fa-solid fa-circle-xmark',
  warning: 'fa-solid fa-triangle-exclamation',
  info: 'fa-solid fa-circle-info',
};
