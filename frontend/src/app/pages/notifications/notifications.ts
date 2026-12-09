import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { NotificationsService } from '../../services/notifications.service';
import { NotificationsStore } from '../../stores/notifications.store';
import { AppNotification, NotificationType } from '../../types/notification.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { provideSpanishPaginator } from '../../utils/paginator';
import { formatRelativeTime, parseUtc } from '../../utils/relative-time';

type View = 'all' | 'unread';

const PAGE_SIZE = 20;

/** Icono de cada tipo de notificación (por tema: afiliación, grupo, deportes, entrenadores). */
export function notificationIcon(type: NotificationType): string {
  if (type.startsWith('Match')) return 'event';
  if (type.startsWith('Training')) return 'fitness_center';
  if (type.startsWith('Payment') || type === 'DuesReminder') return 'payments';
  if (type.startsWith('Membership')) return 'badge';
  if (type.startsWith('Member')) return 'group';
  if (type.startsWith('Enrollment')) return 'sports';
  if (type.startsWith('Committee')) return 'groups';
  if (type.startsWith('SportEvent')) return 'celebration';
  return 'sports_score';
}

/** Si una notificación es una mala noticia (se pinta con el tono de error). */
export function isNegative(type: NotificationType): boolean {
  return /Rejected|Suspended|Cancelled|Removed|Ended|Voided/.test(type);
}

/** Solo rutas internas de la app: "/membership" sí; "//otro-sitio" o "https://…" no. */
export function isInternalLink(link: string | null): link is string {
  return !!link && link.startsWith('/') && !link.startsWith('//') && !link.includes('\\');
}

/** Notificaciones del usuario: todas o solo las no leídas; tocar una la marca como leída y lleva a su pantalla. */
@Component({
  selector: 'app-notifications',
  imports: [
    MatButtonModule,
    MatButtonToggleModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
  ],
  providers: [provideSpanishPaginator()],
  templateUrl: './notifications.html',
  styleUrls: ['../page.scss', './notifications.scss'],
})
export class Notifications {
  private readonly notificationsService = inject(NotificationsService);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly store = inject(NotificationsStore);

  protected readonly pageSize = PAGE_SIZE;
  protected readonly view = signal<View>('all');
  protected readonly page = signal(1);
  protected readonly markingAll = signal(false);

  protected readonly notifications = rxResource({
    params: () => ({
      unreadOnly: this.view() === 'unread',
      page: this.page(),
      pageSize: PAGE_SIZE,
      // Recarga cuando llega una notificación nueva en tiempo real
      received: this.store.lastReceived()?.id,
    }),
    stream: ({ params }) => this.notificationsService.list(params),
  });

  protected readonly result = computed(() =>
    this.notifications.hasValue() ? this.notifications.value() : null,
  );
  protected readonly errorMessage = computed(() => {
    const error = this.notifications.error();
    return error ? toApiErrorMessage(error) : null;
  });

  protected readonly icon = notificationIcon;
  protected readonly isNegative = isNegative;
  protected readonly relativeTime = (iso: string) => formatRelativeTime(iso);
  protected readonly fullDate = (iso: string) =>
    parseUtc(iso).toLocaleString('es-AR', { dateStyle: 'long', timeStyle: 'short' });

  protected setView(view: View): void {
    this.view.set(view);
    this.page.set(1);
  }

  protected changePage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
  }

  protected async open(notification: AppNotification): Promise<void> {
    try {
      await this.store.markRead(notification);
      const readAt = notification.readAt ?? new Date().toISOString();
      this.notifications.update(
        (page) =>
          page && {
            ...page,
            items: page.items.map((n) => (n.id === notification.id ? { ...n, readAt } : n)),
          },
      );
    } catch {
      // Si no se pudo marcar, se navega igual: la notificación queda sin leer
    }
    if (isInternalLink(notification.link)) await this.router.navigateByUrl(notification.link);
  }

  protected async markAllRead(): Promise<void> {
    this.markingAll.set(true);
    try {
      await this.store.markAllRead();
      this.notifications.reload();
    } catch (error) {
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
    } finally {
      this.markingAll.set(false);
    }
  }
}
