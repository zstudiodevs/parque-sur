import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { NotificationsService } from '../../services/notifications.service';
import { NotificationsStore } from '../../stores/notifications.store';
import { AppNotification } from '../../types/notification.type';
import { isInternalLink, isNegative, notificationIcon, Notifications } from './notifications';

const notification = (overrides: Partial<AppNotification> = {}): AppNotification => ({
  id: 'n1',
  type: 'MembershipApproved',
  title: 'Tu afiliación fue aprobada',
  body: 'Ya eres socio de Parque Sur.',
  link: '/membership',
  createdAt: new Date().toISOString(),
  readAt: null,
  ...overrides,
});

describe('Notifications page helpers', () => {
  it('picks an icon per topic', () => {
    expect(notificationIcon('MembershipApproved')).toBe('badge');
    expect(notificationIcon('MemberAdded')).toBe('group');
    expect(notificationIcon('EnrollmentRejected')).toBe('sports');
    expect(notificationIcon('CoachAssigned')).toBe('sports_score');
    expect(notificationIcon('CommitteeAssigned')).toBe('groups');
    expect(notificationIcon('DuesReminder')).toBe('payments');
    expect(notificationIcon('SportEventCreated')).toBe('celebration');
  });

  it('marks bad news', () => {
    expect(isNegative('MembershipRejected')).toBe(true);
    expect(isNegative('EnrollmentEnded')).toBe(true);
    expect(isNegative('MembershipApproved')).toBe(false);
    expect(isNegative('PaymentVoided')).toBe(true);
    expect(isNegative('PaymentRegistered')).toBe(false);
    expect(isNegative('SportEventCancelled')).toBe(true);
  });

  it('only follows internal links', () => {
    expect(isInternalLink('/membership')).toBe(true);
    expect(isInternalLink(null)).toBe(false);
    expect(isInternalLink('https://otro-sitio.test')).toBe(false);
    expect(isInternalLink('//otro-sitio.test')).toBe(false);
  });
});

describe('Notifications', () => {
  const unreadCount = signal(1);
  const lastReceived = signal<AppNotification | null>(null);
  let list: ReturnType<typeof vi.fn>;
  let markRead: ReturnType<typeof vi.fn>;
  let markAllRead: ReturnType<typeof vi.fn>;

  async function render(items: AppNotification[]) {
    list = vi.fn(() => of({ items, total: items.length, page: 1, pageSize: 20 }));
    markRead = vi.fn(() => Promise.resolve());
    markAllRead = vi.fn(() => Promise.resolve());
    TestBed.configureTestingModule({
      imports: [Notifications],
      providers: [
        provideRouter([]),
        { provide: NotificationsService, useValue: { list } },
        {
          provide: NotificationsStore,
          useValue: { unreadCount, lastReceived, markRead, markAllRead },
        },
      ],
    });
    const fixture = TestBed.createComponent(Notifications);
    await fixture.whenStable();
    return fixture;
  }

  it('lists the notifications, highlighting unread ones', async () => {
    const fixture = await render([
      notification(),
      notification({ id: 'n2', title: 'Leída', readAt: new Date().toISOString() }),
    ]);
    const rows = fixture.nativeElement.querySelectorAll('li') as NodeListOf<HTMLElement>;

    expect(rows.length).toBe(2);
    expect(rows[0].classList).toContain('unread');
    expect(rows[0].textContent).toContain('Sin leer');
    expect(rows[1].classList).not.toContain('unread');
    expect(rows[0].querySelector('time')?.textContent?.trim()).toBe('recién');
    expect(list).toHaveBeenCalledWith(expect.objectContaining({ unreadOnly: false, page: 1 }));
  });

  it('shows an empty state', async () => {
    const fixture = await render([]);
    expect(fixture.nativeElement.textContent).toContain('Todavía no tienes notificaciones');
  });

  it('marks as read and navigates to the link when opened', async () => {
    const fixture = await render([notification()]);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    (fixture.nativeElement.querySelector('li button') as HTMLButtonElement).click();
    await fixture.whenStable();

    expect(markRead).toHaveBeenCalledWith(expect.objectContaining({ id: 'n1' }));
    expect(navigate).toHaveBeenCalledWith('/membership');
    expect(fixture.nativeElement.querySelector('li').classList).not.toContain('unread');
  });

  it('marks all as read and reloads', async () => {
    const fixture = await render([notification()]);
    const button = [...fixture.nativeElement.querySelectorAll('button')].find(
      (b: HTMLButtonElement) => b.textContent?.includes('Marcar todas como leídas'),
    ) as HTMLButtonElement;

    button.click();
    await fixture.whenStable();

    expect(markAllRead).toHaveBeenCalled();
    expect(list).toHaveBeenCalledTimes(2);
  });

  it('reloads when a notification arrives in real time', async () => {
    const fixture = await render([notification()]);

    lastReceived.set(notification({ id: 'n9' }));
    await fixture.whenStable();

    expect(list).toHaveBeenCalledTimes(2);
  });
});
