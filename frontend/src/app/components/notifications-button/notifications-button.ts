import { Component, computed, inject } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { NotificationsStore } from '../../stores/notifications.store';

/** Texto del contador: vacío sin pendientes y "99+" desde 100. */
export function formatBadge(count: number): string {
  if (count <= 0) return '';
  return count > 99 ? '99+' : String(count);
}

/** Etiqueta accesible de la campana: "Notificaciones" o "Notificaciones, 3 sin leer". */
export function notificationsLabel(count: number): string {
  if (count <= 0) return 'Notificaciones';
  return `Notificaciones, ${count} sin leer`;
}

/** Campana de la barra superior (móvil) con el contador de no leídas; lleva a `/notifications`. */
@Component({
  selector: 'app-notifications-button',
  imports: [MatIconModule, RouterLink, RouterLinkActive],
  template: `
    <a
      class="bell"
      routerLink="/notifications"
      routerLinkActive="active"
      ariaCurrentWhenActive="page"
      [attr.aria-label]="label()"
    >
      <mat-icon aria-hidden="true">notifications</mat-icon>
      @if (badge(); as badge) {
        <span class="badge" aria-hidden="true">{{ badge }}</span>
      }
    </a>
  `,
  styleUrl: './notifications-button.scss',
})
export class NotificationsButton {
  private readonly store = inject(NotificationsStore);

  protected readonly badge = computed(() => formatBadge(this.store.unreadCount()));
  protected readonly label = computed(() => notificationsLabel(this.store.unreadCount()));
}
