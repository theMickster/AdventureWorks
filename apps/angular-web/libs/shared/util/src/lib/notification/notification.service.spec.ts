import { TestBed } from '@angular/core/testing';
import { NotificationService } from './notification.service';

describe('NotificationService', () => {
  let service: NotificationService;
  const toastMessages = (): string[] => service.notifications().map(({ message }) => message);

  beforeEach(() => {
    vi.useFakeTimers();
    service = TestBed.inject(NotificationService);
  });

  afterEach(() => vi.useRealTimers());

  it('shows a live event for 15 seconds and other toasts for 5', () => {
    service.success('Saved');
    service.live('info', 'Hired');

    vi.advanceTimersByTime(5_000);
    expect(toastMessages()).toEqual(['Hired']);

    vi.advanceTimersByTime(9_999);
    expect(toastMessages()).toEqual(['Hired']);

    vi.advanceTimersByTime(1);
    expect(toastMessages()).toEqual([]);
  });

  it('keeps an error until it is dismissed', () => {
    service.error('Failed');

    vi.advanceTimersByTime(60_000);

    expect(toastMessages()).toEqual(['Failed']);
  });

  it('stays open until both hover and focus have ended, then restarts the full time', () => {
    service.live('info', 'Hired');
    const { id } = service.notifications()[0];

    service.hold(id);
    service.hold(id);
    service.release(id);
    vi.advanceTimersByTime(60_000);
    expect(toastMessages()).toEqual(['Hired']);

    service.release(id);
    vi.advanceTimersByTime(14_999);
    expect(toastMessages()).toEqual(['Hired']);

    vi.advanceTimersByTime(1);
    expect(toastMessages()).toEqual([]);
  });

  it('keeps live events, but not other toasts, in the history after the toast is gone', () => {
    service.success('Saved');
    service.error('Failed');
    service.live('warning', 'Low inventory');

    vi.advanceTimersByTime(15_000);

    expect(service.history().map(({ message }) => message)).toEqual(['Low inventory']);
  });

  it('keeps the 50 newest live events, newest first', () => {
    for (let i = 1; i <= 51; i++) {
      service.live('info', `Event ${i}`);
    }

    const messages = service.history().map(({ message }) => message);
    expect(messages).toHaveLength(50);
    expect(messages[0]).toBe('Event 51');
    expect(messages[49]).toBe('Event 2');
  });

  it('counts only events received since the last mark all read', () => {
    service.live('info', 'First');
    service.markAllRead();
    service.live('info', 'Second');

    expect(service.unreadCount()).toBe(1);
  });

  it('never writes live events to browser storage', () => {
    const setItem = vi.spyOn(Storage.prototype, 'setItem');

    service.live('info', 'Employee 204 was hired.');
    TestBed.tick();

    expect(setItem).not.toHaveBeenCalled();
    setItem.mockRestore();
  });
});
