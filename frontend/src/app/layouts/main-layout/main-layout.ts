import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { ClubLogo } from '../../components/club-logo/club-logo';
import { NotificationsButton } from '../../components/notifications-button/notifications-button';
import { AuthService } from '../../services/auth.service';
import { CoachesService } from '../../services/coaches.service';
import { CommitteesService } from '../../services/committees.service';
import { AuthStore } from '../../stores/auth.store';
import { NotificationsStore } from '../../stores/notifications.store';
import { OnboardingStore } from '../../stores/onboarding.store';
import { BottomBar } from './bottom-bar';
import { initialsOf } from './nav-items';
import { SideNav } from './side-nav';

/**
 * Layout de las pantallas con sesión. Navegación según el ancho (destinos en `nav-items.ts`):
 * - móvil (< 600px): barra superior (marca, notificaciones y menú de usuario) y barra de navegación inferior
 *   (`<app-bottom-bar>`);
 * - tablet (600–1023px): sidenav compacto (`<app-side-nav>` como rail de icono y etiqueta corta);
 * - desktop (≥ 1024px): sidenav expandido con secciones y el usuario abajo.
 * Todas se pintan siempre y cada una se muestra en su ancho con CSS.
 */
@Component({
  selector: 'app-main-layout',
  imports: [
    BottomBar,
    ClubLogo,
    MatButtonModule,
    MatDividerModule,
    MatIconModule,
    MatMenuModule,
    NotificationsButton,
    RouterLink,
    RouterOutlet,
    SideNav,
  ],
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.scss',
})
export class MainLayout {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly store = inject(AuthStore);

  private readonly coachesService = inject(CoachesService);
  protected readonly initials = computed(() => initialsOf(this.store.user()));

  /** Entrena alguna categoría: muestra la sección "Entrenador". Si la consulta falla, simplemente no se muestra. */
  private readonly coach = rxResource({
    stream: () =>
      this.coachesService.getMine().pipe(
        map((dashboard) => dashboard.sports.length > 0),
        catchError(() => of(false)),
      ),
  });
  protected readonly isCoach = computed(() => this.coach.hasValue() && this.coach.value());

  private readonly committeesService = inject(CommitteesService);
  /** Integra la subcomisión de algún deporte: muestra "Subcomisión". Si la consulta falla, no se muestra. */
  private readonly committee = rxResource({
    stream: () =>
      this.committeesService.getMine().pipe(
        map((dashboard) => dashboard.sports.length > 0),
        catchError(() => of(false)),
      ),
  });
  protected readonly isCommittee = computed(
    () => this.committee.hasValue() && this.committee.value(),
  );

  private readonly onboarding = inject(OnboardingStore);
  /** "Mi afiliación" lleva un punto mientras falte afiliarse o elegir un deporte. */
  protected readonly attentionLink = computed(() =>
    this.onboarding.needsAttention() ? '/membership' : null,
  );

  constructor() {
    // Contador de no leídas y avisos en tiempo real mientras dure la sesión (el store se desconecta al cerrarla)
    void inject(NotificationsStore).connect();
  }

  protected logout(): void {
    this.authService.logout().subscribe(() => this.router.navigateByUrl('/login'));
  }
}
