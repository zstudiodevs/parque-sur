import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { firstValueFrom } from 'rxjs';
import { confirm } from '../../components/confirm-dialog/confirm-dialog';
import {
  SportEventDialog,
  SportEventDialogData,
} from '../../components/sport-event/sport-event-dialog';
import { SportEventsService } from '../../services/sport-events.service';
import { SportsService } from '../../services/sports.service';
import { CallupResponse } from '../../types/match.type';
import { SportEvent } from '../../types/sport-event.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { CALLUP_RESPONSES, isOpen } from '../../utils/match';
import { formatRelativeTime } from '../../utils/relative-time';
import { describeAttendance, describeAudience, formatEventDate } from '../../utils/sport-event';

/**
 * Detalle de un evento del deporte: datos, a quién va dirigido y la asistencia (quien no contestó cuenta como que no
 * va). Cada invitado (o su titular) contesta si va; la subcomisión del deporte (o un Admin) ve a todos los invitados,
 * lo edita o lo suspende.
 */
@Component({
  selector: 'app-event-detail',
  imports: [MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './event-detail.html',
  styleUrls: ['../page.scss', '../matches/match-detail.scss'],
})
export class EventDetail {
  private readonly service = inject(SportEventsService);
  private readonly sportsService = inject(SportsService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  /** De la ruta (`/events/:eventId`). */
  readonly eventId = input.required<string>();

  protected readonly resource = rxResource({
    params: () => this.eventId(),
    stream: ({ params }) => this.service.get(params),
  });
  protected readonly event = computed(() =>
    this.resource.hasValue() ? this.resource.value() : null,
  );
  protected readonly errorMessage = computed(() =>
    this.resource.error() ? toApiErrorMessage(this.resource.error()) : null,
  );
  protected readonly busy = signal(false);

  protected readonly open = computed(() => {
    const event = this.event();
    return !!event && isOpen(event);
  });
  protected readonly when = computed(() => {
    const event = this.event();
    return event ? formatEventDate(event) : '';
  });
  protected readonly audience = computed(() => {
    const event = this.event();
    return event ? describeAudience(event) : '';
  });
  protected readonly attendance = computed(() => {
    const event = this.event();
    return event ? describeAttendance(event) : '';
  });
  protected readonly responses = CALLUP_RESPONSES;
  protected readonly ago = (iso: string) => formatRelativeTime(iso);

  protected async respond(
    memberId: string,
    response: Exclude<CallupResponse, 'Pending'>,
  ): Promise<void> {
    await this.run(
      () => firstValueFrom(this.service.respond(this.eventId(), memberId, response)),
      response === 'Confirmed' ? 'Avisaste que va' : 'Avisaste que no va',
    );
  }

  protected async edit(event: SportEvent): Promise<void> {
    let categories;
    try {
      const sport = await firstValueFrom(this.sportsService.getSport(event.sportId));
      categories = sport.categories
        .filter((c) => c.isActive)
        .map((c) => ({ id: c.id, name: c.name }));
    } catch (error) {
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
      return;
    }
    this.dialog
      .open<SportEventDialog, SportEventDialogData, SportEvent>(SportEventDialog, {
        width: '520px',
        data: { event, categories, save: (details) => this.service.update(event.id, details) },
      })
      .afterClosed()
      .subscribe((updated) => {
        if (updated) this.updated(updated, 'Evento actualizado');
      });
  }

  protected cancel(event: SportEvent): void {
    confirm(this.dialog, {
      title: 'Suspender el evento',
      message: `Se avisará a los ${event.invitedCount} invitados. El evento queda en el historial como suspendido.`,
      confirmLabel: 'Suspender',
      danger: true,
    }).subscribe((ok) => {
      if (ok)
        void this.run(() => firstValueFrom(this.service.cancel(event.id)), 'Evento suspendido');
    });
  }

  private async run(action: () => Promise<SportEvent>, done: string): Promise<void> {
    this.busy.set(true);
    try {
      this.updated(await action(), done);
    } catch (error) {
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
    } finally {
      this.busy.set(false);
    }
  }

  private updated(event: SportEvent, message: string): void {
    this.resource.set(event);
    this.snackBar.open(message, undefined, { duration: 3000 });
  }
}
