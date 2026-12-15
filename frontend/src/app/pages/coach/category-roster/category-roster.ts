import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { MatchCard } from '../../../components/match/match-card';
import { CategoryTrainings } from '../../../components/training/category-trainings';
import { ExportButton } from '../../../components/export-button/export-button';
import { MatchDialog, MatchDialogData } from '../../../components/match/match-dialog';
import { CoachesService } from '../../../services/coaches.service';
import { MatchesService } from '../../../services/matches.service';
import { COACH_ROLE_LABELS, RosterPlayer } from '../../../types/coach.type';
import { Match } from '../../../types/match.type';
import { CATEGORY_GENDER_OPTIONS } from '../../../types/sport.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatPhoneNumber, whatsAppUrl } from '../../../utils/phone';
import { describeAgeRange } from '../../../utils/sports';

/** Texto sin tildes ni mayúsculas, para buscar "lucia" y encontrar "Lucía". */
export function normalize(text: string): string {
  return text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLowerCase();
}

/** Si el jugador coincide con la búsqueda (nombre, apellido o número de socio). */
export function matchesPlayer(player: RosterPlayer, query: string): boolean {
  const terms = normalize(query).split(/\s+/).filter(Boolean);
  const haystack = normalize(`${player.firstName} ${player.lastName} ${player.memberNumber ?? ''}`);
  return terms.every((term) => haystack.includes(term));
}

/**
 * Plantel de una categoría que entrena el usuario: sus próximos partidos (con el alta de uno nuevo y su citación) y
 * los jugadores activos y los pendientes de aprobación, con su
 * contacto (y el del titular si son menores) para llamarlos o escribirles por WhatsApp.
 */
@Component({
  selector: 'app-category-roster',
  imports: [
    MatButtonModule,
    CategoryTrainings,
    ExportButton,
    MatchCard,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    RouterLink,
  ],
  templateUrl: './category-roster.html',
  styleUrls: ['../../page.scss', './category-roster.scss'],
})
export class CategoryRoster {
  private readonly coachesService = inject(CoachesService);
  private readonly matchesService = inject(MatchesService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  /** De la ruta (`/coach/categories/:categoryId`). */
  readonly categoryId = input.required<string>();

  protected readonly search = signal('');
  /** Descarga el plantel (con la búsqueda aplicada) como planilla de Excel. */
  protected readonly exportRoster = () =>
    this.coachesService.exportMyRoster(this.categoryId(), this.search());

  protected readonly roster = rxResource({
    params: () => this.categoryId(),
    stream: ({ params }) => this.coachesService.getMyRoster(params),
  });

  protected readonly matches = rxResource({
    params: () => this.categoryId(),
    stream: ({ params }) => this.matchesService.getByCategory(params),
  });
  protected readonly upcoming = computed(() =>
    this.matches.hasValue() ? this.matches.value() : null,
  );
  protected readonly matchesError = computed(() =>
    this.matches.error() ? toApiErrorMessage(this.matches.error()) : null,
  );

  /** Alta de un partido con los jugadores activos para citar (todos marcados de entrada); lleva a su detalle. */
  protected newMatch(): void {
    const players = (this.data()?.players ?? [])
      .filter((p) => p.status === 'Active')
      .map((p) => ({ memberId: p.memberId, name: `${p.lastName}, ${p.firstName}` }));
    this.dialog
      .open<MatchDialog, MatchDialogData, Match>(MatchDialog, {
        width: '520px',
        data: {
          players,
          save: (details, calledMemberIds) =>
            this.matchesService.create({
              ...details,
              categoryId: this.categoryId(),
              calledMemberIds,
            }),
        },
      })
      .afterClosed()
      .subscribe((match) => {
        if (match) void this.router.navigate(['/matches', match.id]);
      });
  }

  protected readonly data = computed(() => (this.roster.hasValue() ? this.roster.value() : null));
  protected readonly errorMessage = computed(() =>
    this.roster.error() ? toApiErrorMessage(this.roster.error()) : null,
  );

  /** "Sub 14 · Femenino", "13 a 14 años · Principal". */
  protected readonly title = computed(() => {
    const data = this.data();
    if (!data) return '';
    const gender = CATEGORY_GENDER_OPTIONS.find((o) => o.value === data.categoryGender)?.label;
    return gender ? `${data.categoryName} · ${gender}` : data.categoryName;
  });
  protected readonly subtitle = computed(() => {
    const data = this.data();
    if (!data) return '';
    // Sin rol: la ve como integrante de la subcomisión del deporte
    const role = data.role ? COACH_ROLE_LABELS[data.role] : 'Subcomisión';
    return `${describeAgeRange(data.minAge, data.maxAge)} · ${role}`;
  });
  /** Vuelve al panel desde el que se llegó: el del entrenador o el de la subcomisión. */
  protected readonly back = computed(() =>
    this.data()?.role === null
      ? { link: '/committee', label: 'Mis deportes' }
      : { link: '/coach', label: 'Mis categorías' },
  );

  protected readonly players = computed(() => {
    const query = this.search().trim();
    const players = this.data()?.players ?? [];
    return query ? players.filter((p) => matchesPlayer(p, query)) : players;
  });

  protected readonly formatPhone = formatPhoneNumber;
  protected readonly whatsApp = whatsAppUrl;
  protected readonly telLink = (phone: string) => `tel:${phone}`;
  protected readonly mailLink = (email: string) => `mailto:${email}`;
}
