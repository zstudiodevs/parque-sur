import { effect, inject, Injectable, InjectionToken, signal } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environment/environment';
import { AuthService } from '../services/auth.service';
import { NotificationsService } from '../services/notifications.service';
import { AppNotification } from '../types/notification.type';
import { AuthStore } from './auth.store';

/** Evento del hub con cada notificación nueva (`NotificationsHub.NotificationCreated` en la API). */
export const NOTIFICATION_CREATED = 'notificationCreated';

/** Lo que el store usa de una `HubConnection` de SignalR (en los tests, un doble). */
export interface NotificationsHubConnection {
  on(event: string, handler: (notification: AppNotification) => void): void;
  onreconnected(callback: () => void): void;
  onclose(callback: (error?: Error) => void): void;
  start(): Promise<void>;
  stop(): Promise<void>;
}

export type NotificationsHubFactory = (
  accessTokenFactory: () => Promise<string>,
) => Promise<NotificationsHubConnection>;

/**
 * Crea la conexión al hub. `@microsoft/signalr` se carga recién aquí (import dinámico) para no sumarlo al bundle
 * inicial. Sin credenciales (cookies): el token va en `accessTokenFactory` y basta la política CORS de la API.
 */
export const NOTIFICATIONS_HUB_FACTORY = new InjectionToken<NotificationsHubFactory>(
  'NOTIFICATIONS_HUB_FACTORY',
  {
    providedIn: 'root',
    factory: () => async (accessTokenFactory) => {
      const signalR = await import('@microsoft/signalr');
      return new signalR.HubConnectionBuilder()
        .withUrl(environment.hubUrl, { accessTokenFactory, withCredentials: false })
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Warning)
        .build();
    },
  },
);

/** Si la conexión se cae del todo (o no llega a abrirse), se reintenta cada tanto mientras haya sesión. */
export const RECONNECT_DELAY_MS = 30_000;
/** Margen con que se renueva el access token antes de conectar (el hub corta la conexión cuando vence). */
const TOKEN_REFRESH_MARGIN_MS = 30_000;

/**
 * Notificaciones del usuario de la sesión: contador de no leídas y conexión en tiempo real al hub. `MainLayout`
 * llama a `connect()`; al cerrar la sesión (por cualquier vía) se desconecta y se limpia solo.
 */
@Injectable({
  providedIn: 'root',
})
export class NotificationsStore {
  private readonly authStore = inject(AuthStore);
  private readonly authService = inject(AuthService);
  private readonly notificationsService = inject(NotificationsService);
  private readonly hubFactory = inject(NOTIFICATIONS_HUB_FACTORY);
  private readonly snackBar = inject(MatSnackBar);
  private readonly router = inject(Router);

  private readonly _unreadCount = signal(0);
  private readonly _lastReceived = signal<AppNotification | null>(null);

  /** No leídas del usuario. */
  readonly unreadCount = this._unreadCount.asReadonly();
  /** La última notificación que llegó en tiempo real (las pantallas la usan para recargar). */
  readonly lastReceived = this._lastReceived.asReadonly();

  private connection: NotificationsHubConnection | null = null;
  private connecting = false;
  private retryTimer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    // Logout, refresh fallido o sesión rechazada al arrancar: todos limpian AuthStore
    effect(() => {
      if (!this.authStore.isAuthenticated()) void this.disconnect();
    });
  }

  /** Carga el contador y abre la conexión en tiempo real (idempotente). */
  async connect(): Promise<void> {
    if (this.connection || this.connecting || !this.authStore.isAuthenticated()) return;
    this.connecting = true;
    this.refreshCount();

    try {
      const connection = await this.hubFactory(() => this.accessToken());
      connection.on(NOTIFICATION_CREATED, (notification) => this.received(notification));
      // Tras un corte pudo haber llegado algo: el contador se vuelve a pedir
      connection.onreconnected(() => this.refreshCount());
      connection.onclose(() => {
        if (this.connection !== connection) return;
        this.connection = null;
        this.scheduleRetry();
      });
      await connection.start();
      if (!this.authStore.isAuthenticated()) {
        await connection.stop();
        return;
      }
      this.connection = connection;
    } catch {
      // API caída o sin red: el contador ya se pidió por HTTP; se reintenta más tarde
      this.scheduleRetry();
    } finally {
      this.connecting = false;
    }
  }

  /** Cierra la conexión y olvida el estado (al cerrar sesión). */
  async disconnect(): Promise<void> {
    this.clearRetry();
    const connection = this.connection;
    this.connection = null;
    this._unreadCount.set(0);
    this._lastReceived.set(null);
    if (connection) await connection.stop().catch(() => undefined);
  }

  /** Vuelve a pedir el contador de no leídas. */
  refreshCount(): void {
    this.notificationsService.unreadCount().subscribe({
      next: ({ count }) => this._unreadCount.set(count),
      error: () => undefined,
    });
  }

  /** La marca como leída (si no lo estaba) y descuenta. */
  markRead(notification: AppNotification): Promise<void> {
    if (notification.readAt) return Promise.resolve();
    return firstValueFrom(this.notificationsService.markRead(notification.id)).then(() =>
      this._unreadCount.update((count) => Math.max(0, count - 1)),
    );
  }

  markAllRead(): Promise<void> {
    return firstValueFrom(this.notificationsService.markAllRead()).then(() =>
      this._unreadCount.set(0),
    );
  }

  private received(notification: AppNotification): void {
    this._unreadCount.update((count) => count + 1);
    this._lastReceived.set(notification);

    // En la pantalla de notificaciones ya se ve en la lista
    if (this.router.url.startsWith('/notifications')) return;
    this.snackBar
      .open(notification.title, 'Ver', { duration: 6000 })
      .onAction()
      .subscribe(() => void this.router.navigateByUrl('/notifications'));
  }

  /** El token para conectar; si está por vencer, primero se renueva (con el refresh compartido de la app). */
  private async accessToken(): Promise<string> {
    const token = this.authStore.accessToken();
    if (token && expiresWithin(token, TOKEN_REFRESH_MARGIN_MS)) {
      const tokens = await firstValueFrom(this.authService.refresh()).catch(() => null);
      return tokens?.accessToken ?? '';
    }
    return token ?? '';
  }

  private scheduleRetry(): void {
    this.clearRetry();
    if (!this.authStore.isAuthenticated()) return;
    this.retryTimer = setTimeout(() => {
      this.retryTimer = null;
      void this.connect();
    }, RECONNECT_DELAY_MS);
  }

  private clearRetry(): void {
    if (this.retryTimer) clearTimeout(this.retryTimer);
    this.retryTimer = null;
  }
}

/** Si el JWT vence dentro de `marginMs` (o no se puede leer su vencimiento). No valida la firma. */
export function expiresWithin(token: string, marginMs: number, now = Date.now()): boolean {
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const { exp } = JSON.parse(atob(payload)) as { exp?: number };
    return typeof exp !== 'number' || exp * 1000 - now < marginMs;
  } catch {
    return true;
  }
}
