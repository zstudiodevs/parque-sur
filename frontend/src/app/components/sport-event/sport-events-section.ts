import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { SportEventsService } from '../../services/sport-events.service';
import { SportEvent } from '../../types/sport-event.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { SportEventAnswer, SportEventCard } from './sport-event-card';
import { SportEventDialog, SportEventDialogData } from './sport-event-dialog';

/**
 * Los próximos eventos de un deporte, para quien los gestiona (Admin o subcomisión), con "Nuevo evento". Al crearlo
 * lleva a su detalle.
 */
@Component({
  selector: 'app-sport-events',
  imports: [MatButtonModule, MatIconModule, MatProgressSpinnerModule, SportEventCard],
  template: `
    <div class="section-header">
      <h3 [id]="'events-' + sportId()">Eventos</h3>
      <button mat-stroked-button type="button" (click)="create()">
        <mat-icon>add</mat-icon>
        Nuevo evento
      </button>
    </div>

    @if (errorMessage(); as message) {
      <div class="alert" role="alert">
        <mat-icon>error</mat-icon>
        <span>{{ message }}</span>
      </div>
    } @else if (!events()) {
      <div class="state" aria-live="polite">
        <mat-progress-spinner mode="indeterminate" diameter="28" />
      </div>
    } @else if (events()!.length === 0) {
      <p class="muted">
        No hay eventos por delante. Crea uno para todo el deporte o para algunas categorías: les
        llega el aviso y pueden contestar si van.
      </p>
    } @else {
      <div class="agenda" [attr.aria-labelledby]="'events-' + sportId()">
        @for (e of events(); track e.id) {
          <app-sport-event-card
            [event]="e"
            [busy]="saving() === e.id"
            (respond)="respond($event)"
          />
        }
      </div>
    }
  `,
  styleUrls: ['../../pages/page.scss', './sport-events-section.scss'],
})
export class SportEventsSection {
  private readonly service = inject(SportEventsService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly router = inject(Router);

  readonly sportId = input.required<string>();
  /** Categorías activas del deporte, para elegir a quién va dirigido. */
  readonly categories = input.required<{ id: string; name: string }[]>();

  protected readonly resource = rxResource({
    params: () => this.sportId(),
    stream: ({ params }) => this.service.getBySport(params),
  });
  protected readonly events = computed(() =>
    this.resource.hasValue() ? this.resource.value() : null,
  );
  protected readonly errorMessage = computed(() =>
    this.resource.error() ? toApiErrorMessage(this.resource.error()) : null,
  );
  protected readonly saving = signal<string | null>(null);

  protected create(): void {
    this.dialog
      .open<SportEventDialog, SportEventDialogData, SportEvent>(SportEventDialog, {
        width: '520px',
        data: {
          categories: this.categories(),
          save: (details) => this.service.create({ ...details, sportId: this.sportId() }),
        },
      })
      .afterClosed()
      .subscribe((created) => {
        if (!created) return;
        this.snackBar.open('Evento creado', undefined, { duration: 3000 });
        void this.router.navigate(['/events', created.id]);
      });
  }

  protected async respond({ event, memberId, response }: SportEventAnswer): Promise<void> {
    this.saving.set(event.id);
    try {
      const updated = await firstValueFrom(this.service.respond(event.id, memberId, response));
      this.resource.update((list) => list?.map((e) => (e.id === updated.id ? updated : e)));
    } catch (error) {
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
    } finally {
      this.saving.set(null);
    }
  }
}
