import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom, Observable } from 'rxjs';
import { TrainingSlot } from '../../types/training.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { TRAINING_LIMITS } from '../../utils/validation';

export interface CancelTrainingDialogData {
  /** "Martes 29/9 de 18:00 a 19:30". */
  when: string;
  save: (reason: string | null) => Observable<TrainingSlot>;
}

/** Suspende un día de entrenamiento con un motivo opcional ("Lluvia"). Se cierra con el horario. */
@Component({
  selector: 'app-cancel-training-dialog',
  imports: [
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  template: `
    <h2 mat-dialog-title>Suspender el entrenamiento</h2>
    <mat-dialog-content>
      @if (error(); as message) {
        <div class="alert" role="alert">
          <mat-icon>error</mat-icon>
          <span>{{ message }}</span>
        </div>
      }
      <p class="group-label">{{ data.when }}. Se avisará a los jugadores.</p>
      <mat-form-field appearance="outline">
        <mat-label>Motivo (opcional)</mat-label>
        <input
          matInput
          autocomplete="off"
          placeholder="Lluvia"
          [attr.maxlength]="maxLength"
          [value]="reason()"
          (input)="reason.set($any($event.target).value)"
        />
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close [disabled]="saving()">Volver</button>
      <button mat-flat-button type="button" class="danger" [disabled]="saving()" (click)="save()">
        @if (saving()) {
          <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
        }
        Suspender
      </button>
    </mat-dialog-actions>
  `,
  styleUrl: '../dialog-form.scss',
  styles: `
    .danger {
      --mat-button-filled-container-color: var(--mat-sys-error);
      --mat-button-filled-label-text-color: var(--mat-sys-on-error);
    }
  `,
})
export class CancelTrainingDialog {
  protected readonly data = inject<CancelTrainingDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef =
    inject<MatDialogRef<CancelTrainingDialog, TrainingSlot>>(MatDialogRef);

  protected readonly maxLength = TRAINING_LIMITS.cancelReasonMax;
  protected readonly reason = signal('');
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async save(): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    try {
      this.dialogRef.close(await firstValueFrom(this.data.save(this.reason().trim() || null)));
    } catch (error) {
      this.error.set(toApiErrorMessage(error));
    } finally {
      this.saving.set(false);
    }
  }
}
