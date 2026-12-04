import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule, MatMenuPanel } from '@angular/material/menu';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { ClubLogo } from '../../components/club-logo/club-logo';
import {
  formatBadge,
  notificationsLabel,
} from '../../components/notifications-button/notifications-button';
import { AuthStore } from '../../stores/auth.store';
import { NotificationsStore } from '../../stores/notifications.store';
import {
  ACCOUNT_NAV,
  officeNav,
  attentionLabel,
  initialsOf,
  NavItem,
  sportsNav,
  sportsNavTitle,
} from './nav-items';

/**
 * Navegación lateral de tablet y desktop: compacta (rail de icono y etiqueta corta) en tablet y expandida (con los
 * títulos de sección y los datos del usuario) desde 1024px. Abajo, las notificaciones (con el contador de no leídas)
 * y el acceso al menú de usuario del layout.
 */
@Component({
  selector: 'app-side-nav',
  imports: [ClubLogo, MatIconModule, MatMenuModule, NgTemplateOutlet, RouterLink, RouterLinkActive],
  template: `
    <nav aria-label="Navegación principal">
      <a class="brand" routerLink="/" aria-label="Club Parque Sur, inicio">
        <app-club-logo [size]="40" />
        <span class="brand-name"><span>Club</span>Parque Sur</span>
      </a>

      <div class="groups">
        @if (adminNav().length) {
          <div class="group" role="group" aria-labelledby="nav-admin">
            <span class="section" id="nav-admin">Administración</span>
            @for (item of adminNav(); track item.link) {
              <ng-container
                [ngTemplateOutlet]="link"
                [ngTemplateOutletContext]="{ $implicit: item }"
              />
            }
          </div>
        }
        @if (sportsNav().length) {
          <div class="group" role="group" aria-labelledby="nav-coach">
            <span class="section" id="nav-coach">{{ sportsTitle() }}</span>
            @for (item of sportsNav(); track item.link) {
              <ng-container
                [ngTemplateOutlet]="link"
                [ngTemplateOutletContext]="{ $implicit: item }"
              />
            }
          </div>
        }
        <div class="group" role="group" aria-labelledby="nav-account">
          <span class="section" id="nav-account">Mi cuenta</span>
          @for (item of accountNav; track item.link) {
            <ng-container
              [ngTemplateOutlet]="link"
              [ngTemplateOutletContext]="{ $implicit: item }"
            />
          }
        </div>
      </div>

      <a
        class="nav-link notifications"
        routerLink="/notifications"
        routerLinkActive="active"
        ariaCurrentWhenActive="page"
        [attr.aria-label]="notificationsLabel()"
      >
        <span class="indicator" aria-hidden="true"
          ><mat-icon>notifications</mat-icon>
          @if (badge(); as badge) {
            <span class="badge">{{ badge }}</span>
          }
        </span>
        <span class="nav-label" aria-hidden="true">
          <span class="label-full">Notificaciones</span>
          <span class="label-short">Avisos</span>
        </span>
      </a>

      <button
        class="user"
        type="button"
        aria-label="Menú de usuario"
        [matMenuTriggerFor]="userMenu()"
      >
        <span class="avatar" aria-hidden="true">
          @if (initials()) {
            {{ initials() }}
          } @else {
            <mat-icon>person</mat-icon>
          }
        </span>
        @if (store.user(); as user) {
          <span class="user-text" aria-hidden="true">
            <strong>{{ user.firstName }} {{ user.lastName }}</strong>
            <span>{{ user.email }}</span>
          </span>
        }
        <mat-icon class="user-more" aria-hidden="true">more_vert</mat-icon>
      </button>
    </nav>

    <ng-template #link let-item>
      <a
        class="nav-link"
        [routerLink]="item.link"
        routerLinkActive="active"
        [routerLinkActiveOptions]="{ exact: !!item.exact }"
        ariaCurrentWhenActive="page"
        [attr.aria-label]="navLabel(item)"
      >
        <span class="indicator" aria-hidden="true"
          ><mat-icon>{{ item.icon }}</mat-icon>
          @if (item.link === attentionLink()) {
            <span class="attention-dot"></span>
          }
        </span>
        <span class="nav-label" aria-hidden="true">
          <span class="label-full">{{ item.label }}</span>
          <span class="label-short">{{ item.shortLabel ?? item.label }}</span>
        </span>
      </a>
    </ng-template>
  `,
  styleUrls: ['./nav-link.scss', './side-nav.scss'],
})
export class SideNav {
  /** Menú de usuario del layout (el mismo que abre el avatar de la barra superior en móvil). */
  readonly userMenu = input.required<MatMenuPanel>();
  /** El usuario entrena alguna categoría (lo resuelve el layout). */
  readonly isCoach = input(false);
  /** El usuario integra la subcomisión de algún deporte (lo resuelve el layout). */
  readonly isCommittee = input(false);
  /** Destino con un paso pendiente (p. ej. "Mi afiliación" sin afiliarse): lleva un punto. */
  readonly attentionLink = input<string | null>(null);

  protected readonly store = inject(AuthStore);
  private readonly notifications = inject(NotificationsStore);
  protected readonly accountNav = ACCOUNT_NAV;
  protected readonly adminNav = computed(() =>
    officeNav(this.store.isStaff(), this.store.isAdmin()),
  );
  protected readonly sportsNav = computed(() => sportsNav(this.isCoach(), this.isCommittee()));
  protected readonly sportsTitle = computed(() =>
    sportsNavTitle(this.isCoach(), this.isCommittee()),
  );
  protected readonly initials = computed(() => initialsOf(this.store.user()));
  protected readonly badge = computed(() => formatBadge(this.notifications.unreadCount()));
  protected navLabel(item: NavItem): string {
    return item.link === this.attentionLink() ? attentionLabel(item) : item.label;
  }
  protected readonly notificationsLabel = computed(() =>
    notificationsLabel(this.notifications.unreadCount()),
  );
}
