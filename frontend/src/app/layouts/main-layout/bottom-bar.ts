import { Component, computed, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter, map } from 'rxjs';
import { AuthStore } from '../../stores/auth.store';
import { bottomBarItems, NavItem } from './nav-items';

/**
 * Barra de navegación inferior (solo móvil). Con más destinos de los que caben (Admin), los que sobran van al
 * menú "Más", que se marca activo cuando el destino actual está dentro.
 */
@Component({
  selector: 'app-bottom-bar',
  imports: [MatIconModule, MatMenuModule, RouterLink, RouterLinkActive],
  template: `
    <nav aria-label="Navegación principal">
      @for (item of items().main; track item.link) {
        <a
          class="nav-link"
          [routerLink]="item.link"
          routerLinkActive="active"
          [routerLinkActiveOptions]="{ exact: !!item.exact }"
          ariaCurrentWhenActive="page"
          [attr.aria-label]="item.label"
        >
          <span class="indicator" aria-hidden="true"
            ><mat-icon>{{ item.icon }}</mat-icon></span
          >
          <span class="nav-label" aria-hidden="true">{{ item.shortLabel ?? item.label }}</span>
        </a>
      }
      @if (items().more.length) {
        <button
          class="nav-link"
          type="button"
          aria-label="Más destinos"
          [class.active]="moreActive()"
          [matMenuTriggerFor]="moreMenu"
        >
          <span class="indicator" aria-hidden="true"><mat-icon>menu</mat-icon></span>
          <span class="nav-label" aria-hidden="true">Más</span>
        </button>
      }
    </nav>

    <mat-menu #moreMenu="matMenu" yPosition="above" xPosition="before">
      @for (item of items().more; track item.link) {
        <a
          mat-menu-item
          [routerLink]="item.link"
          routerLinkActive="menu-active"
          [routerLinkActiveOptions]="{ exact: !!item.exact }"
          ariaCurrentWhenActive="page"
        >
          <mat-icon>{{ item.icon }}</mat-icon>
          <span>{{ item.label }}</span>
        </a>
      }
    </mat-menu>
  `,
  styleUrls: ['./nav-link.scss', './bottom-bar.scss'],
})
export class BottomBar {
  private readonly router = inject(Router);
  private readonly store = inject(AuthStore);

  /** El usuario entrena alguna categoría (lo resuelve el layout). */
  readonly isCoach = input(false);

  protected readonly items = computed(() => bottomBarItems(this.store.isAdmin(), this.isCoach()));

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url),
    ),
    { initialValue: this.router.url },
  );
  protected readonly moreActive = computed(() => {
    this.url();
    return this.items().more.some((item) => this.isActive(item));
  });

  private isActive(item: NavItem): boolean {
    return this.router.isActive(item.link, {
      paths: item.exact ? 'exact' : 'subset',
      queryParams: 'ignored',
      fragment: 'ignored',
      matrixParams: 'ignored',
    });
  }
}
