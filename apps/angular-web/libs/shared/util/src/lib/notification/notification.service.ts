import { computed, Injectable, signal } from '@angular/core';

/** Visual style of a notification toast. */
export type NotificationType = 'success' | 'error' | 'warning' | 'info';

/** A single notification in the toast queue. */
export interface Notification {
  id: string;
  type: NotificationType;
  message: string;
  autoDismiss: boolean;
}

/** A live event kept for the notification center. */
export interface NotificationHistoryEntry {
  id: string;
  type: NotificationType;
  message: string;
  receivedAt: Date;
  read: boolean;
}

interface DismissTimer {
  durationMs: number;
  handle: ReturnType<typeof setTimeout>;
  /** Hover and keyboard focus each hold the toast open, and can overlap. */
  holds: number;
}

const AUTO_DISMISS_MS = 5000;
// Live events arrive while the user is looking elsewhere, so they stay up longer.
const LIVE_DISMISS_MS = 15_000;
const HISTORY_LIMIT = 50;

/**
 * Signal-based notification service. Manages the toasts displayed by ToastContainerComponent and the live event history
 * displayed by NotificationCenterComponent. History can hold employee data, so it is never written to browser storage.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  /** Current notifications in the queue. */
  readonly notifications = signal<Notification[]>([]);

  private readonly historyEntries = signal<NotificationHistoryEntry[]>([]);
  private readonly timers = new Map<string, DismissTimer>();

  /** Live events received since the page loaded, newest first. */
  readonly history = this.historyEntries.asReadonly();
  readonly unreadCount = computed(() => this.history().filter((entry) => !entry.read).length);

  /** Show a success toast (auto-dismisses after 5s). */
  success(message: string): void {
    this.add('success', message, AUTO_DISMISS_MS);
  }

  /** Show an error toast (stays until manually dismissed). */
  error(message: string): void {
    this.add('error', message);
  }

  /** Show a warning toast (auto-dismisses after 5s). */
  warning(message: string): void {
    this.add('warning', message, AUTO_DISMISS_MS);
  }

  /** Show an info toast (auto-dismisses after 5s). */
  info(message: string): void {
    this.add('info', message, AUTO_DISMISS_MS);
  }

  /** Show a toast for a live event (auto-dismisses after 15s) and add it to the history. */
  live(type: Exclude<NotificationType, 'error'>, message: string): void {
    const id = this.add(type, message, LIVE_DISMISS_MS);
    this.historyEntries.update((entries) =>
      [{ id, type, message, receivedAt: new Date(), read: false }, ...entries].slice(0, HISTORY_LIMIT),
    );
  }

  /** Remove a notification by ID. */
  dismiss(id: string): void {
    clearTimeout(this.timers.get(id)?.handle);
    this.timers.delete(id);
    this.notifications.update((list) => list.filter((n) => n.id !== id));
  }

  /** Keep a toast open until a matching {@link release}. */
  hold(id: string): void {
    const timer = this.timers.get(id);
    if (timer) {
      timer.holds++;
      clearTimeout(timer.handle);
    }
  }

  /** Undo one {@link hold}. The last one restarts the toast's full display time. */
  release(id: string): void {
    const timer = this.timers.get(id);
    if (timer && --timer.holds === 0) {
      timer.handle = this.scheduleDismiss(id, timer.durationMs);
    }
  }

  markAllRead(): void {
    this.historyEntries.update((entries) => entries.map((entry) => ({ ...entry, read: true })));
  }

  clearHistory(): void {
    this.historyEntries.set([]);
  }

  /** Remove every toast and history entry, so nothing carries over to the next user. */
  reset(): void {
    this.notifications().forEach(({ id }) => this.dismiss(id));
    this.clearHistory();
  }

  private add(type: NotificationType, message: string, durationMs?: number): string {
    const id = crypto.randomUUID();
    this.notifications.update((list) => [...list, { id, type, message, autoDismiss: durationMs !== undefined }]);

    if (durationMs !== undefined) {
      this.timers.set(id, { durationMs, handle: this.scheduleDismiss(id, durationMs), holds: 0 });
    }

    return id;
  }

  private scheduleDismiss(id: string, durationMs: number): ReturnType<typeof setTimeout> {
    return setTimeout(() => this.dismiss(id), durationMs);
  }
}
