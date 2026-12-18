import { Component, computed, inject, signal } from '@angular/core';
import {
  form,
  FormField,
  FormSubmitOptions,
  maxLength,
  required,
  submit,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom, Observable } from 'rxjs';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { freeTextRule } from '../../../utils/safe-text';
import { MEMBERSHIP_LIMITS as L } from '../../../utils/validation';

export interface RejectDialogData<T> {
  /** "Rechazar solicitud", "Rechazar inscripción"… */
  title: string;
  /** A quién se le muestra el motivo. */
  hint: string;
  /** Rechaza con el motivo escrito (el diálogo no conoce el recurso). */
  save: (reason: string) => Observable<T>;
  /** Texto del botón ("Rechazar" por defecto; "Anular" para cuotas y pagos). */
  action?: string;
  /** Largo máximo del motivo (el de los rechazos por defecto). */
  maxLength?: number;
}

/** Rechazo con motivo obligatorio (solicitudes de afiliación, inscripciones). Se cierra con lo que devuelva `save`. */
@Component({
  selector: 'app-reject-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  template: `
    <h2 mat-dialog-title>{{ data.title }}</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">{{ data.hint }}</p>
        <mat-form-field appearance="outline">
          <mat-label>Motivo</mat-label>
          <textarea matInput rows="3" [formField]="rejectForm.reason"></textarea>
          <mat-error>{{ rejectForm.reason().errors()[0]?.message }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">
          Cancelar
        </button>
        <button mat-flat-button type="submit" class="danger" [disabled]="submitting()">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          {{ data.action ?? 'Rechazar' }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
  styles: `
    .danger {
      --mat-button-filled-container-color: var(--mat-sys-error);
      --mat-button-filled-label-text-color: var(--mat-sys-on-error);
    }
  `,
})
export class RejectDialog<T> {
  protected readonly data = inject<RejectDialogData<T>>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<RejectDialog<T>, T>>(MatDialogRef);

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal({ reason: '' });
  private readonly maxReason = this.data.maxLength ?? L.rejectionReason.max;
  protected readonly rejectForm = form(this.model, (path) => {
    required(path.reason, { message: 'Indica el motivo' });
    maxLength(path.reason, this.maxReason, {
      message: `Máximo ${this.maxReason} caracteres`,
    });
    freeTextRule(path.reason);
  });
  protected readonly submitting = computed(() => this.rejectForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, { reason: string }> = {
    action: async () => {
      this.error.set(null);
      try {
        const result = await firstValueFrom(this.data.save(this.model().reason.trim()));
        this.dialogRef.close(result);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.rejectForm, this.submission);
  }
}
