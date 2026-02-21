import { TestBed } from '@angular/core/testing';
import { NotificationService } from '@adventureworks-web/shared/util';
import { ToastContainerComponent } from './toast-container';

describe('ToastContainerComponent', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it.each([
    ['mouseenter', 'mouseleave'],
    ['focusin', 'focusout'],
  ])('keeps a toast open between %s and %s', (start, end) => {
    const service = TestBed.inject(NotificationService);
    const fixture = TestBed.createComponent(ToastContainerComponent);
    service.live('info', 'Employee 204 was hired.');
    fixture.detectChanges();
    const toast = (fixture.nativeElement as HTMLElement).querySelector('[role="alert"]');

    toast?.dispatchEvent(new Event(start));
    vi.advanceTimersByTime(60_000);
    expect(service.notifications()).toHaveLength(1);

    toast?.dispatchEvent(new Event(end));
    vi.advanceTimersByTime(15_000);
    expect(service.notifications()).toHaveLength(0);
  });
});
