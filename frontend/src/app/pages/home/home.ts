import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { firstValueFrom } from 'rxjs';
import { CallupAnswer, MatchCard } from '../../components/match/match-card';
import { MatchesService } from '../../services/matches.service';
import { TrainingsService } from '../../services/trainings.service';
import { AuthStore } from '../../stores/auth.store';
import { NotificationsStore } from '../../stores/notifications.store';
import { toApiErrorMessage } from '../../utils/api-errors';
import { formatTrainingDay, shortTime } from '../../utils/training';

/**
 * Inicio: el saludo y el cronograma del socio: los próximos partidos que entrena o en los que está citado él o
 * alguien de su grupo (se contesta la citación ahí mismo) y los entrenamientos de la semana. Se recarga cuando llega
 * un aviso nuevo.
 */
@Component({
  selector: 'app-home',
  imports: [MatchCard, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './home.html',
  styleUrls: ['../page.scss', './home.scss'],
})
export class Home {
  protected readonly store = inject(AuthStore);
  private readonly matchesService = inject(MatchesService);
  private readonly trainingsService = inject(TrainingsService);
  private readonly notifications = inject(NotificationsStore);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly agenda = rxResource({
    // Un aviso nuevo (citación, cambio, suspensión) puede cambiar la agenda
    params: () => ({ received: this.notifications.lastReceived()?.id }),
    stream: () => this.matchesService.getMine(),
  });
  protected readonly matches = computed(() =>
    this.agenda.hasValue() ? this.agenda.value() : null,
  );
  protected readonly errorMessage = computed(() =>
    this.agenda.error() ? toApiErrorMessage(this.agenda.error()) : null,
  );
  protected readonly trainings = rxResource({
    // Un aviso nuevo (horario, suspensión) puede cambiar la semana
    params: () => ({ received: this.notifications.lastReceived()?.id }),
    stream: () => this.trainingsService.getMine(7),
  });
  protected readonly week = computed(() =>
    this.trainings.hasValue() ? this.trainings.value() : null,
  );
  protected readonly trainingsError = computed(() =>
    this.trainings.error() ? toApiErrorMessage(this.trainings.error()) : null,
  );
  protected readonly day = formatTrainingDay;
  protected readonly time = shortTime;

  /** Partido cuya respuesta se está guardando. */
  protected readonly saving = signal<string | null>(null);

  protected async respond({ match, memberId, response }: CallupAnswer): Promise<void> {
    this.saving.set(match.id);
    try {
      const updated = await firstValueFrom(
        this.matchesService.respond(match.id, memberId, response),
      );
      this.agenda.update((list) => list?.map((m) => (m.id === updated.id ? updated : m)));
      this.snackBar.open(
        response === 'Confirmed' ? 'Asistencia confirmada' : 'Avisaste que no va',
        undefined,
        {
          duration: 3000,
        },
      );
    } catch (error) {
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
    } finally {
      this.saving.set(null);
    }
  }
}
