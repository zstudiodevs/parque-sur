import { Component, computed, inject, signal } from '@angular/core';
import { form, FormField, FormSubmitOptions, maxLength, required, submit } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { Membership } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { MEMBERSHIP_LIMITS as L } from '../../../utils/validation';

export interface RejectMembershipDialogData {
  membership: Membership;
}

/** Rechaza una solicitud con un motivo, que el socio verá en "Mi afiliación". Se cierra con la afiliación rechazada. */
@Component({
  selector: 'app-reject-membership-dialog',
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
    <h2 mat-dialog-title>Rechazar solicitud</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">El socio verá el motivo y podrá volver a solicitar.</p>
        <mat-form-field appearance="outline">
          <mat-label>Motivo</mat-label>
          <textarea matInput rows="3" [formField]="rejectForm.reason"></textarea>
          <mat-error>{{ rejectForm.reason().errors()[0]?.message }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">Cancelar</button>
        <button mat-flat-button type="submit" class="danger" [disabled]="submitting()">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          Rechazar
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
export class RejectMembershipDialog {
  private readonly data = inject<RejectMembershipDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<RejectMembershipDialog, Membership>>(MatDialogRef);
  private readonly membershipsService = inject(MembershipsService);

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal({ reason: '' });
  protected readonly rejectForm = form(this.model, (path) => {
    required(path.reason, { message: 'Indica el motivo' });
    maxLength(path.reason, L.rejectionReason.max, { message: `Máximo ${L.rejectionReason.max} caracteres` });
  });
  protected readonly submitting = computed(() => this.rejectForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, { reason: string }> = {
    action: async () => {
      this.error.set(null);
      try {
        const rejected = await firstValueFrom(
          this.membershipsService.reject(this.data.membership.id, this.model().reason.trim()),
        );
        this.dialogRef.close(rejected);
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
