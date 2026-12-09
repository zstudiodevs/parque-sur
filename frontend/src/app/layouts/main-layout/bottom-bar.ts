import { Component, computed, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter, map } from 'rxjs';
import { AuthStore } from '../../stores/auth.store';
import { attentionLabel, bottomBarItems, NavItem, officeNav, sportsNav } from './nav-items';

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
          [attr.aria-label]="navLabel(item)"
        >
          <span class="indicator" aria-hidden="true"
            ><mat-icon>{{ item.icon }}</mat-icon>
            @if (item.link === attentionLink()) {
              <span class="attention-dot"></span>
            }
          </span>
          <span class="nav-label" aria-hidden="true">{{ item.shortLabel ?? item.label }}</span>
        </a>
      }
      @if (items().more.length) {
        <button
          class="nav-link"
          type="button"
          [attr.aria-label]="
            moreAttention() ? 'Más destinos: hay un paso pendiente' : 'Más destinos'
          "
          [class.active]="moreActive()"
          [matMenuTriggerFor]="moreMenu"
        >
          <span class="indicator" aria-hidden="true"
            ><mat-icon>menu</mat-icon>
            @if (moreAttention()) {
              <span class="attention-dot"></span>
            }
          </span>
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
          @if (item.link === attentionLink()) {
            <span class="attention-dot inline" aria-hidden="true"></span>
            <span class="visually-hidden">: tienes un paso pendiente</span>
          }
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
  /** El usuario integra la subcomisión de algún deporte (lo resuelve el layout). */
  readonly isCommittee = input(false);
  /** Destino con un paso pendiente (p. ej. "Mi afiliación" sin afiliarse): lleva un punto. */
  readonly attentionLink = input<string | null>(null);

  protected readonly items = computed(() =>
    bottomBarItems(
      officeNav(this.store.isStaff(), this.store.isAdmin()),
      sportsNav(this.isCoach(), this.isCommittee()),
    ),
  );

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

  /** El destino con el paso pendiente quedó dentro de "Más". */
  protected readonly moreAttention = computed(() =>
    this.items().more.some((item) => item.link === this.attentionLink()),
  );

  protected navLabel(item: NavItem): string {
    return item.link === this.attentionLink() ? attentionLabel(item) : item.label;
  }

  private isActive(item: NavItem): boolean {
    return this.router.isActive(item.link, {
      paths: item.exact ? 'exact' : 'subset',
      queryParams: 'ignored',
      fragment: 'ignored',
      matrixParams: 'ignored',
    });
  }
}
