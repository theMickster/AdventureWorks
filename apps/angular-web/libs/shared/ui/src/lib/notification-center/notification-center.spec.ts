import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NotificationService } from '@adventureworks-web/shared/util';
import { NotificationCenterComponent } from './notification-center';

describe('NotificationCenterComponent', () => {
  let fixture: ComponentFixture<NotificationCenterComponent>;
  let service: NotificationService;
  const query = (id: string): HTMLElement | null =>
    (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>(`#aw-notification-center-${id}`);

  beforeEach(async () => {
    service = TestBed.inject(NotificationService);
    fixture = TestBed.createComponent(NotificationCenterComponent);
    await fixture.whenStable();
  });

  it('shows an empty state and no badge before any event arrives', () => {
    expect(query('list')?.textContent).toContain('No live events yet.');
    expect(query('badge')).toBeNull();
    expect(query('trigger')?.getAttribute('aria-label')).toBe('Notifications');
  });

  it('lists a live event and announces the unread count on the bell', async () => {
    service.live('info', 'Employee 204 was hired.');
    await fixture.whenStable();

    expect(query('list')?.textContent).toContain('Employee 204 was hired.');
    expect(query('badge')?.textContent).toBe('1');
    expect(query('trigger')?.getAttribute('aria-label')).toBe('Notifications, 1 unread');
  });

  it('removes the badge but keeps the events when all are marked read', async () => {
    service.live('info', 'Employee 204 was hired.');
    await fixture.whenStable();

    query('mark-read')?.click();
    await fixture.whenStable();

    expect(query('badge')).toBeNull();
    expect(query('list')?.textContent).toContain('Employee 204 was hired.');
  });

  it('empties the list when cleared', async () => {
    service.live('info', 'Employee 204 was hired.');
    await fixture.whenStable();

    query('clear')?.click();
    await fixture.whenStable();

    expect(query('list')?.textContent).toContain('No live events yet.');
  });

  it.each(['mark-read', 'clear'])('moves focus to the panel when %s removes its own button', async (button) => {
    // A closed popover cannot take focus, so the call is checked rather than document.activeElement.
    const focus = vi.spyOn(query('panel') as HTMLElement, 'focus');
    service.live('info', 'Employee 204 was hired.');
    await fixture.whenStable();

    query(button)?.click();
    await fixture.whenStable();

    expect(query(button)).toBeNull();
    expect(focus).toHaveBeenCalledOnce();
  });
});
