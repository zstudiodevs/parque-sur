import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { firstValueFrom } from 'rxjs';
import { CallupAnswer, MatchCard } from '../../components/match/match-card';
import { isGuidedStep, OnboardingCard } from '../../components/onboarding-card/onboarding-card';
import { SportEventAnswer, SportEventCard } from '../../components/sport-event/sport-event-card';
import { MatchesService } from '../../services/matches.service';
import { SportEventsService } from '../../services/sport-events.service';
import { SportsService } from '../../services/sports.service';
import { TrainingsService } from '../../services/trainings.service';
import { AuthStore } from '../../stores/auth.store';
import { NotificationsStore } from '../../stores/notifications.store';
import { OnboardingStore } from '../../stores/onboarding.store';
import { toApiErrorMessage } from '../../utils/api-errors';
import { formatTrainingDay, shortTime } from '../../utils/training';

/**
 * Inicio: el saludo, el próximo paso del recorrido del socio mientras no se haya afiliado e inscripto a un deporte
 * (`<app-onboarding-card>`), y el cronograma: los próximos partidos que entrena o en los que está citado él o
 * alguien de su grupo (se contesta la citación ahí mismo), los eventos de sus deportes (solo si hay alguno) y los
 * entrenamientos de la semana. Sin afiliación (o con
 * la solicitud en revisión) el cronograma no se muestra: estaría vacío. Se recarga cuando llega un aviso nuevo.
 */
@Component({
  selector: 'app-home',
  imports: [MatchCard, MatIconModule, MatProgressSpinnerModule, OnboardingCard, SportEventCard],
  templateUrl: './home.html',
  styleUrls: ['../page.scss', './home.scss'],
})
export class Home {
  protected readonly store = inject(AuthStore);
  private readonly matchesService = inject(MatchesService);
  private readonly trainingsService = inject(TrainingsService);
  private readonly sportEventsService = inject(SportEventsService);
  private readonly notifications = inject(NotificationsStore);
  private readonly snackBar = inject(MatSnackBar);
  private readonly sportsService = inject(SportsService);
  protected readonly onboarding = inject(OnboardingStore);

  /** Paso a mostrar en la tarjeta del recorrido, o `null` si no corresponde (ya se inscribió, o "Ahora no"). */
  protected readonly guidedStep = computed(() => {
    const step = this.onboarding.step();
    if (!isGuidedStep(step)) return null;
    return step === 'enroll' && this.onboarding.enrollDismissed() ? null : step;
  });
  protected readonly isFamily = computed(
    () => this.onboarding.membership()?.plan.kind === 'Family',
  );
  /** Sin afiliación o con la solicitud en revisión no hay partidos ni entrenamientos que mostrar. */
  protected readonly showSchedule = computed(() => {
    const step = this.onboarding.step();
    return step !== 'request' && step !== 'pending';
  });

  /** Deportes del club, para contar qué se puede practicar antes de afiliarse. */
  private readonly sports = rxResource({
    params: () => (this.guidedStep() === 'request' ? true : undefined),
    stream: () => this.sportsService.getSports(),
  });
  protected readonly sportNames = computed(() =>
    this.sports.hasValue()
      ? this.sports
          .value()
          .filter((s) => s.isActive)
          .map((s) => s.name)
      : [],
  );

  protected readonly agenda = rxResource({
    // Un aviso nuevo (citación, cambio, suspensión) puede cambiar la agenda
    params: () =>
      this.showSchedule() ? { received: this.notifications.lastReceived()?.id } : undefined,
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
    params: () =>
      this.showSchedule() ? { received: this.notifications.lastReceived()?.id } : undefined,
    stream: () => this.trainingsService.getMine(7),
  });
  protected readonly week = computed(() =>
    this.trainings.hasValue() ? this.trainings.value() : null,
  );
  protected readonly trainingsError = computed(() =>
    this.trainings.error() ? toApiErrorMessage(this.trainings.error()) : null,
  );
  protected readonly events = rxResource({
    // Un aviso nuevo (evento, cambio, suspensión) puede cambiar la lista
    params: () =>
      this.showSchedule() ? { received: this.notifications.lastReceived()?.id } : undefined,
    stream: () => this.sportEventsService.getMine(),
  });
  protected readonly sportEvents = computed(() =>
    this.events.hasValue() ? this.events.value() : null,
  );
  protected readonly eventsError = computed(() =>
    this.events.error() ? toApiErrorMessage(this.events.error()) : null,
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

  protected async respondEvent({ event, memberId, response }: SportEventAnswer): Promise<void> {
    this.saving.set(event.id);
    try {
      const updated = await firstValueFrom(
        this.sportEventsService.respond(event.id, memberId, response),
      );
      this.events.update((list) => list?.map((e) => (e.id === updated.id ? updated : e)));
      this.snackBar.open(
        response === 'Confirmed' ? 'Avisaste que va' : 'Avisaste que no va',
        undefined,
        { duration: 3000 },
      );
    } catch (error) {
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
    } finally {
      this.saving.set(null);
    }
  }
}
