import { Component, computed, inject, signal } from '@angular/core';
import {
  email,
  form,
  FormField,
  FormSubmitOptions,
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
import { Membership } from '../../types/membership.type';
import { toApiErrorMessage } from '../../utils/api-errors';

export interface AccountMemberDialogData {
  /** Suma a la persona por el email de su cuenta (autogestión o administración). */
  save: (email: string) => Observable<Membership>;
}

/** Suma al grupo a alguien que ya tiene cuenta (15 años o más). Se cierra con la afiliación actualizada. */
@Component({
  selector: 'app-account-member-dialog',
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
    <h2 mat-dialog-title>Sumar a alguien con cuenta</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">
          Escribe el email con el que se registró. Si todavía no tiene cuenta, tiene que crearla
          primero.
        </p>
        <mat-form-field appearance="outline">
          <mat-label>Email</mat-label>
          <input
            matInput
            type="email"
            inputmode="email"
            autocomplete="off"
            autocapitalize="off"
            spellcheck="false"
            [formField]="memberForm.email"
          />
          <mat-error>{{ memberForm.email().errors()[0]?.message }}</mat-error>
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
          Sumar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../dialog-form.scss',
})
export class AccountMemberDialog {
  private readonly data = inject<AccountMemberDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AccountMemberDialog, Membership>>(MatDialogRef);

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal({ email: '' });
  protected readonly memberForm = form(this.model, (path) => {
    required(path.email, { message: 'Introduce el email' });
    email(path.email, { message: 'Introduce un email válido' });
  });
  protected readonly submitting = computed(() => this.memberForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, { email: string }> = {
    action: async () => {
      this.error.set(null);
      try {
        const membership = await firstValueFrom(this.data.save(this.model().email.trim()));
        this.dialogRef.close(membership);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.memberForm, this.submission);
  }
}
