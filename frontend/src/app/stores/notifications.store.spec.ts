import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { environment } from '../../environment/environment';
import { AppNotification } from '../types/notification.type';
import { AuthStore } from './auth.store';
import {
  expiresWithin,
  NOTIFICATION_CREATED,
  NOTIFICATIONS_HUB_FACTORY,
  NotificationsHubConnection,
  NotificationsStore,
  RECONNECT_DELAY_MS,
} from './notifications.store';

const api = `${environment.apiUrl}/notifications`;

/** JWT sin firma válida con el vencimiento indicado (el store solo lee `exp`). */
function jwt(expiresInMs: number): string {
  const payload = btoa(JSON.stringify({ exp: Math.floor((Date.now() + expiresInMs) / 1000) }));
  return `h.${payload.replace(/=+$/, '')}.s`;
}

/** Doble de la HubConnection de SignalR: permite emitir eventos del servidor. */
class FakeHub implements NotificationsHubConnection {
  handlers = new Map<string, (n: AppNotification) => void>();
  reconnected?: () => void;
  closed?: (error?: Error) => void;
  start = vi.fn(() => Promise.resolve());
  stop = vi.fn(() => Promise.resolve());

  on(event: string, handler: (n: AppNotification) => void): void {
    this.handlers.set(event, handler);
  }
  onreconnected(callback: () => void): void {
    this.reconnected = callback;
  }
  onclose(callback: (error?: Error) => void): void {
    this.closed = callback;
  }
  emit(notification: AppNotification): void {
    this.handlers.get(NOTIFICATION_CREATED)!(notification);
  }
}

const notification = (id = 'n1'): AppNotification => ({
  id,
  type: 'MembershipApproved',
  title: 'Tu afiliación fue aprobada',
  body: 'Ya eres socio de Parque Sur.',
  link: '/membership',
  createdAt: '2026-09-27T15:00:00Z',
  readAt: null,
});

describe('NotificationsStore', () => {
  let hubs: FakeHub[];
  let tokenFactories: (() => Promise<string>)[];
  let snackOpen: ReturnType<typeof vi.fn>;
  let store: NotificationsStore;
  let authStore: AuthStore;
  let httpMock: HttpTestingController;

  let failStart: boolean;

  beforeEach(() => {
    localStorage.clear();
    failStart = false;
    hubs = [];
    tokenFactories = [];
    snackOpen = vi.fn(() => ({ onAction: () => of() }));
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: MatSnackBar, useValue: { open: snackOpen } },
        {
          provide: NOTIFICATIONS_HUB_FACTORY,
          useValue: (factory: () => Promise<string>) => {
            tokenFactories.push(factory);
            const hub = new FakeHub();
            if (failStart) hub.start.mockRejectedValue(new Error('offline'));
            hubs.push(hub);
            return Promise.resolve(hub);
          },
        },
      ],
    });
    authStore = TestBed.inject(AuthStore);
    authStore.setTokens({ accessToken: jwt(15 * 60_000), refreshToken: 'r' });
    store = TestBed.inject(NotificationsStore);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.useRealTimers();
    authStore.clear();
  });

  async function connect(count = 2) {
    const connecting = store.connect();
    httpMock.expectOne(`${api}/unread-count`).flush({ count });
    await connecting;
  }

  it('loads the unread count and starts the hub once', async () => {
    await connect(2);
    await store.connect();

    expect(store.unreadCount()).toBe(2);
    expect(hubs.length).toBe(1);
    expect(hubs[0].start).toHaveBeenCalledTimes(1);
  });

  it('does not connect without a session', async () => {
    authStore.clear();
    TestBed.tick();

    await store.connect();

    expect(hubs.length).toBe(0);
    httpMock.expectNone(`${api}/unread-count`);
  });

  it('counts a new notification, exposes it and shows a snack bar', async () => {
    await connect(2);

    hubs[0].emit(notification());

    expect(store.unreadCount()).toBe(3);
    expect(store.lastReceived()?.id).toBe('n1');
    expect(snackOpen).toHaveBeenCalledWith('Tu afiliación fue aprobada', 'Ver', { duration: 6000 });
  });

  it('does not show the snack bar on the notifications page', async () => {
    await connect();
    vi.spyOn(TestBed.inject(Router), 'url', 'get').mockReturnValue('/notifications');

    hubs[0].emit(notification());

    expect(snackOpen).not.toHaveBeenCalled();
  });

  it('reloads the count after reconnecting', async () => {
    await connect(2);

    hubs[0].reconnected!();
    httpMock.expectOne(`${api}/unread-count`).flush({ count: 5 });

    expect(store.unreadCount()).toBe(5);
  });

  it('retries later when the connection closes', async () => {
    await connect();
    vi.useFakeTimers();

    hubs[0].closed!(new Error('down'));
    await vi.advanceTimersByTimeAsync(RECONNECT_DELAY_MS);
    httpMock.expectOne(`${api}/unread-count`).flush({ count: 0 });
    await vi.runOnlyPendingTimersAsync();

    expect(hubs.length).toBe(2);
  });

  it('keeps the HTTP count and retries later when the hub cannot start', async () => {
    vi.useFakeTimers();
    failStart = true;
    const connecting = store.connect();
    httpMock.expectOne(`${api}/unread-count`).flush({ count: 1 });
    await connecting;

    expect(store.unreadCount()).toBe(1);
    expect(hubs.length).toBe(1);

    failStart = false;
    await vi.advanceTimersByTimeAsync(RECONNECT_DELAY_MS);
    httpMock.expectOne(`${api}/unread-count`).flush({ count: 1 });
    await vi.runOnlyPendingTimersAsync();

    expect(hubs.length).toBe(2);
    expect(hubs[1].start).toHaveBeenCalled();
  });

  it('disconnects and resets when the session ends', async () => {
    await connect(3);

    authStore.clear();
    TestBed.tick();
    await Promise.resolve();

    expect(hubs[0].stop).toHaveBeenCalled();
    expect(store.unreadCount()).toBe(0);
  });

  it('gives the hub the current token, refreshing it first when about to expire', async () => {
    await connect();
    const current = authStore.accessToken();
    expect(await tokenFactories[0]()).toBe(current);

    authStore.setTokens({ accessToken: jwt(10_000), refreshToken: 'r' });
    const token = tokenFactories[0]();
    const fresh = jwt(15 * 60_000);
    httpMock
      .expectOne(`${environment.apiUrl}/auth/refresh`)
      .flush({
        accessToken: fresh,
        refreshToken: 'r2',
        accessTokenExpiresAt: '',
        refreshTokenExpiresAt: '',
      });

    expect(await token).toBe(fresh);
  });

  it('marks one as read (only if unread) and all as read', async () => {
    await connect(3);

    const read = store.markRead(notification());
    httpMock.expectOne(`${api}/n1/read`).flush(null);
    await read;
    expect(store.unreadCount()).toBe(2);

    await store.markRead({ ...notification('n2'), readAt: '2026-09-27T16:00:00Z' });
    httpMock.expectNone(`${api}/n2/read`);

    const all = store.markAllRead();
    httpMock.expectOne(`${api}/read-all`).flush(null);
    await all;
    expect(store.unreadCount()).toBe(0);
  });
});

describe('expiresWithin', () => {
  it('reads the exp claim', () => {
    const now = Date.now();
    expect(expiresWithin(jwt(60_000), 30_000, now)).toBe(false);
    expect(expiresWithin(jwt(10_000), 30_000, now)).toBe(true);
  });

  it('treats unreadable tokens as expiring', () => {
    expect(expiresWithin('no-es-un-jwt', 30_000)).toBe(true);
  });
});
