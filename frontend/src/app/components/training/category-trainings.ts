import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TrainingsService } from '../../services/trainings.service';
import { TrainingSlot } from '../../types/training.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import {
  describeSlot,
  formatTrainingDay,
  shortTime,
  SlotOccurrence,
  upcomingOccurrences,
} from '../../utils/training';
import { confirm } from '../confirm-dialog/confirm-dialog';
import { CancelTrainingDialog, CancelTrainingDialogData } from './cancel-training-dialog';
import { TrainingDialog, TrainingDialogData } from './training-dialog';

/** Días hacia adelante que se muestran para suspender o restablecer. */
const UPCOMING_DAYS = 14;

/**
 * Entrenamientos de una categoría para su entrenador (o un Admin): los horarios fijos (alta, edición y baja) y los
 * próximos días de entrenamiento, que se pueden suspender (con motivo) y restablecer. Cada cambio avisa a los jugadores.
 */
@Component({
  selector: 'app-category-trainings',
  imports: [MatButtonModule, MatIconModule, MatMenuModule, MatProgressSpinnerModule],
  template: `
    <div class="section-header">
      <h2 id="trainings-title">Entrenamientos</h2>
      <button mat-stroked-button type="button" (click)="create()">
        <mat-icon>add</mat-icon>
        Nuevo horario
      </button>
    </div>

    @if (errorMessage(); as message) {
      <div class="alert" role="alert">
        <mat-icon>error</mat-icon>
        <span>{{ message }}</span>
      </div>
    } @else if (slots() === null) {
      <div class="state" aria-live="polite">
        <mat-progress-spinner mode="indeterminate" diameter="24" />
      </div>
    } @else if (slots()!.length === 0) {
      <p class="muted">
        No hay horarios de entrenamiento. Cárgalos para que los jugadores los vean en su inicio.
      </p>
    } @else {
      <ul class="slots surface" aria-label="Horarios">
        @for (slot of slots(); track slot.id) {
          <li>
            <mat-icon aria-hidden="true">schedule</mat-icon>
            <span class="what">
              {{ describe(slot) }}
              @if (slot.location) {
                <span class="muted">{{ slot.location }}</span>
              }
            </span>
            <button
              mat-icon-button
              type="button"
              [matMenuTriggerFor]="slotMenu"
              [attr.aria-label]="'Opciones del ' + describe(slot)"
            >
              <mat-icon>more_vert</mat-icon>
            </button>
            <mat-menu #slotMenu="matMenu">
              <button mat-menu-item type="button" (click)="edit(slot)">
                <mat-icon>edit</mat-icon>
                <span>Editar</span>
              </button>
              <button mat-menu-item type="button" (click)="remove(slot)">
                <mat-icon>delete</mat-icon>
                <span>Quitar</span>
              </button>
            </mat-menu>
          </li>
        }
      </ul>

      <h3>Próximas dos semanas</h3>
      <ul class="days" aria-label="Próximos entrenamientos">
        @for (o of upcoming(); track o.slot.id + o.date) {
          <li [class.cancelled]="o.isCancelled">
            <span class="when">
              {{ day(o.date) }} · {{ time(o.slot.startTime) }}–{{ time(o.slot.endTime) }}
            </span>
            @if (o.isCancelled) {
              <span class="badge negative">Suspendido</span>
              @if (o.cancelReason) {
                <span class="muted">{{ o.cancelReason }}</span>
              }
              <button mat-button type="button" (click)="restore(o)">Restablecer</button>
            } @else {
              <button mat-button type="button" class="danger" (click)="cancel(o)">Suspender</button>
            }
          </li>
        }
      </ul>
    }
  `,
  styleUrls: ['../../pages/page.scss', './category-trainings.scss'],
})
export class CategoryTrainings {
  private readonly trainingsService = inject(TrainingsService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  readonly categoryId = input.required<string>();

  private readonly resource = rxResource({
    params: () => this.categoryId(),
    stream: ({ params }) => this.trainingsService.getByCategory(params),
  });
  protected readonly slots = computed(() =>
    this.resource.hasValue() ? this.resource.value() : null,
  );
  protected readonly errorMessage = computed(() =>
    this.resource.error() ? toApiErrorMessage(this.resource.error()) : null,
  );
  protected readonly upcoming = computed(() =>
    upcomingOccurrences(this.slots() ?? [], UPCOMING_DAYS, new Date()),
  );

  protected readonly describe = describeSlot;
  protected readonly day = formatTrainingDay;
  protected readonly time = shortTime;

  protected create(): void {
    this.openDialog(
      {
        save: (request) => this.trainingsService.create(this.categoryId(), request),
      },
      'Horario creado',
    );
  }

  protected edit(slot: TrainingSlot): void {
    this.openDialog(
      { slot, save: (request) => this.trainingsService.update(slot.id, request) },
      'Horario actualizado',
    );
  }

  protected remove(slot: TrainingSlot): void {
    confirm(this.dialog, {
      title: 'Quitar el horario',
      message: `${describeSlot(slot)}: se avisará a los jugadores que ya no se entrena ese día.`,
      confirmLabel: 'Quitar',
      danger: true,
    }).subscribe((ok) => {
      if (!ok) return;
      this.trainingsService.delete(slot.id).subscribe({
        next: () => {
          this.resource.update((list) => list?.filter((s) => s.id !== slot.id));
          this.snackBar.open('Horario quitado', undefined, { duration: 3000 });
        },
        error: (error) =>
          this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 }),
      });
    });
  }

  protected cancel(occurrence: SlotOccurrence): void {
    this.dialog
      .open<CancelTrainingDialog, CancelTrainingDialogData, TrainingSlot>(CancelTrainingDialog, {
        width: '440px',
        data: {
          when: `${formatTrainingDay(occurrence.date)} de ${shortTime(occurrence.slot.startTime)} a ${shortTime(occurrence.slot.endTime)}`,
          save: (reason) =>
            this.trainingsService.cancel(occurrence.slot.id, occurrence.date, reason),
        },
      })
      .afterClosed()
      .subscribe((slot) => {
        if (slot) this.replaced(slot, 'Entrenamiento suspendido');
      });
  }

  protected restore(occurrence: SlotOccurrence): void {
    this.trainingsService.restore(occurrence.slot.id, occurrence.date).subscribe({
      next: (slot) => this.replaced(slot, 'Entrenamiento restablecido'),
      error: (error) => this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 }),
    });
  }

  private openDialog(data: TrainingDialogData, done: string): void {
    this.dialog
      .open<TrainingDialog, TrainingDialogData, TrainingSlot>(TrainingDialog, {
        width: '440px',
        data,
      })
      .afterClosed()
      .subscribe((slot) => {
        if (slot) {
          // El orden (día y hora) lo decide la API
          this.resource.reload();
          this.snackBar.open(done, undefined, { duration: 3000 });
        }
      });
  }

  private replaced(slot: TrainingSlot, message: string): void {
    this.resource.update((list) => list?.map((s) => (s.id === slot.id ? slot : s)));
    this.snackBar.open(message, undefined, { duration: 3000 });
  }
}
