import { Component, computed, inject, signal } from '@angular/core';
import {
  form,
  FormField,
  FormSubmitOptions,
  maxLength,
  required,
  submit,
  validate,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom, Observable } from 'rxjs';
import { DayOfWeek, TrainingSlot, TrainingSlotRequest } from '../../types/training.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { apiTime, DAYS, shortTime } from '../../utils/training';
import { freeTextRule } from '../../utils/safe-text';
import { TRAINING_LIMITS } from '../../utils/validation';

export interface TrainingDialogData {
  /** Horario a editar; sin él, es un alta. */
  slot?: TrainingSlot;
  save: (request: TrainingSlotRequest) => Observable<TrainingSlot>;
}

interface TrainingModel {
  dayOfWeek: DayOfWeek;
  startTime: string;
  endTime: string;
  location: string;
}

const TIME = /^([01]\d|2[0-3]):[0-5]\d$/;

/** Alta o edición de un horario fijo de entrenamiento (día, horas y lugar). Se cierra con el horario guardado. */
@Component({
  selector: 'app-training-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  template: `
    <h2 mat-dialog-title>{{ data.slot ? 'Editar horario' : 'Nuevo horario' }}</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">Se repite todas las semanas. Los jugadores reciben un aviso.</p>

        <mat-form-field appearance="outline">
          <mat-label>Día</mat-label>
          <mat-select [formField]="trainingForm.dayOfWeek">
            @for (day of days; track day.value) {
              <mat-option [value]="day.value">{{ day.label }}</mat-option>
            }
          </mat-select>
        </mat-form-field>

        <div class="row">
          <mat-form-field appearance="outline">
            <mat-label>Desde</mat-label>
            <input matInput type="time" [formField]="trainingForm.startTime" />
            <mat-error>{{ trainingForm.startTime().errors()[0]?.message }}</mat-error>
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Hasta</mat-label>
            <input matInput type="time" [formField]="trainingForm.endTime" />
            <mat-error>{{ trainingForm.endTime().errors()[0]?.message }}</mat-error>
          </mat-form-field>
        </div>

        <mat-form-field appearance="outline">
          <mat-label>Lugar (opcional)</mat-label>
          <input matInput autocomplete="off" [formField]="trainingForm.location" />
          <mat-error>{{ trainingForm.location().errors()[0]?.message }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>

      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">
          Cancelar
        </button>
        <button mat-flat-button type="submit" [disabled]="submitting()">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          Guardar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../dialog-form.scss',
})
export class TrainingDialog {
  protected readonly data = inject<TrainingDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<TrainingDialog, TrainingSlot>>(MatDialogRef);

  protected readonly days = DAYS;
  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<TrainingModel>({
    dayOfWeek: this.data.slot?.dayOfWeek ?? 'Tuesday',
    startTime: this.data.slot ? shortTime(this.data.slot.startTime) : '',
    endTime: this.data.slot ? shortTime(this.data.slot.endTime) : '',
    location: this.data.slot?.location ?? '',
  });

  protected readonly trainingForm = form(this.model, (path) => {
    required(path.startTime, { message: 'Indica la hora' });
    required(path.endTime, { message: 'Indica la hora' });
    validate(path.startTime, ({ value }) =>
      value() && !TIME.test(value()) ? { kind: 'time', message: 'Hora no válida' } : null,
    );
    validate(path.endTime, ({ value, valueOf }) => {
      if (!value()) return null;
      if (!TIME.test(value())) return { kind: 'time', message: 'Hora no válida' };
      const start = valueOf(path.startTime);
      return TIME.test(start) && value() <= start
        ? { kind: 'endBeforeStart', message: 'Tiene que ser después del inicio' }
        : null;
    });
    maxLength(path.location, TRAINING_LIMITS.locationMax, {
      message: `Como máximo ${TRAINING_LIMITS.locationMax} caracteres`,
    });
    freeTextRule(path.location);
  });

  protected readonly submitting = computed(() => this.trainingForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, TrainingModel> = {
    action: async () => {
      this.error.set(null);
      const { dayOfWeek, startTime, endTime, location } = this.model();
      try {
        const slot = await firstValueFrom(
          this.data.save({
            dayOfWeek,
            startTime: apiTime(startTime),
            endTime: apiTime(endTime),
            location: location.trim() || null,
          }),
        );
        this.dialogRef.close(slot);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
    onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.trainingForm, this.submission);
  }
}
