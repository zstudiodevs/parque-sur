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
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom, Observable } from 'rxjs';
import { Role, ROLES } from '../../../types/auth.type';
import { AssignStaffRoleRequest, ROLE_INFO, StaffMember } from '../../../types/staff.type';
import { toApiErrorMessage } from '../../../utils/api-errors';

export interface StaffDialogData {
  save: (request: AssignStaffRoleRequest) => Observable<StaffMember>;
}

interface StaffModel {
  email: string;
  role: Role;
}

/** Da un rol de administración a un usuario (por el email de su cuenta). Se cierra con el usuario. */
@Component({
  selector: 'app-staff-dialog',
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
    <h2 mat-dialog-title>Agregar al personal</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">
          Tiene que tener una cuenta en la app. Escribe el email con el que se registró.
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
            [formField]="staffForm.email"
          />
          <mat-error>{{ staffForm.email().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <!-- dynamic: la descripción del rol ocupa más de una línea -->
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Rol</mat-label>
          <mat-select [formField]="staffForm.role">
            @for (role of roles; track role) {
              <mat-option [value]="role">{{ roleInfo[role].label }}</mat-option>
            }
          </mat-select>
          <mat-hint>{{ roleInfo[model().role].description }}</mat-hint>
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
          Agregar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
})
export class StaffDialog {
  protected readonly data = inject<StaffDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffDialog, StaffMember>>(MatDialogRef);

  /** La Secretaría primero: es el rol que se da habitualmente. */
  protected readonly roles: Role[] = [ROLES.secretary, ROLES.admin];
  protected readonly roleInfo = ROLE_INFO;

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<StaffModel>({ email: '', role: ROLES.secretary });

  protected readonly staffForm = form(this.model, (path) => {
    required(path.email, { message: 'Introduce el email' });
    email(path.email, { message: 'Introduce un email válido' });
  });

  protected readonly submitting = computed(() => this.staffForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, StaffModel> = {
    action: async () => {
      this.error.set(null);
      const { email, role } = this.model();
      try {
        const member = await firstValueFrom(this.data.save({ email: email.trim(), role }));
        this.dialogRef.close(member);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
    onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.staffForm, this.submission);
  }
}
