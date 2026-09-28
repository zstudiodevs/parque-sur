import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NotificationsStore } from '../../stores/notifications.store';
import { formatBadge, notificationsLabel, NotificationsButton } from './notifications-button';

describe('formatBadge', () => {
  it('is empty without unread and caps at 99+', () => {
    expect(formatBadge(0)).toBe('');
    expect(formatBadge(-1)).toBe('');
    expect(formatBadge(7)).toBe('7');
    expect(formatBadge(99)).toBe('99');
    expect(formatBadge(100)).toBe('99+');
  });
});

describe('notificationsLabel', () => {
  it('says how many are unread', () => {
    expect(notificationsLabel(0)).toBe('Notificaciones');
    expect(notificationsLabel(3)).toBe('Notificaciones, 3 sin leer');
  });
});

describe('NotificationsButton', () => {
  const unreadCount = signal(0);

  async function render() {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: NotificationsStore, useValue: { unreadCount } }],
    });
    const fixture = TestBed.createComponent(NotificationsButton);
    await fixture.whenStable();
    return fixture;
  }

  it('links to the notifications page without badge when all are read', async () => {
    unreadCount.set(0);
    const fixture = await render();
    const link = fixture.nativeElement.querySelector('a') as HTMLAnchorElement;

    expect(link.getAttribute('href')).toBe('/notifications');
    expect(link.getAttribute('aria-label')).toBe('Notificaciones');
    expect(fixture.nativeElement.querySelector('.badge')).toBeNull();
  });

  it('shows the unread count and updates it', async () => {
    unreadCount.set(4);
    const fixture = await render();
    expect(fixture.nativeElement.querySelector('.badge').textContent.trim()).toBe('4');

    unreadCount.set(120);
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('.badge').textContent.trim()).toBe('99+');
    expect(fixture.nativeElement.querySelector('a').getAttribute('aria-label')).toBe(
      'Notificaciones, 120 sin leer',
    );
  });
});
