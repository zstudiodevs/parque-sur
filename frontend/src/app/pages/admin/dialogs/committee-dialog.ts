import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  email,
  form,
  FormField,
  FormSubmitOptions,
  required,
  submit,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { firstValueFrom, map, Observable } from 'rxjs';
import { AssignCommitteeRequest, CommitteeAssignment } from '../../../types/committee.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { DateMask } from '../../../utils/date-mask';
import { provideSpanishDates, startOfToday, toIsoDate } from '../../../utils/dates';

export interface CommitteeDialogData {
  sportId: string;
  sportName: string;
  save: (request: AssignCommitteeRequest) => Observable<CommitteeAssignment>;
}

interface CommitteeModel {
  email: string;
  from: Date | null;
}

const DATE_ERROR_MESSAGES: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
};

/** Suma un socio (por el email de su cuenta) a la subcomisión de un deporte. Se cierra con la asignación. */
@Component({
  selector: 'app-committee-dialog',
  imports: [
    DateMask,
    FormField,
    MatButtonModule,
    MatDatepickerModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  // Proveedores de fechas a nivel de componente: en la raíz arrastrarían el datepicker al bundle inicial.
  providers: [provideSpanishDates()],
  template: `
    <h2 mat-dialog-title>Agregar a la subcomisión</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">
          Gestionará los partidos y entrenamientos de todas las categorías de {{ data.sportName }}.
          Tiene que ser socio activo del club: escribe el email con el que se registró.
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
            [formField]="committeeForm.email"
          />
          <mat-error>{{ committeeForm.email().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Desde</mat-label>
          <input
            matInput
            inputmode="numeric"
            placeholder="dd/mm/aaaa"
            [matDatepicker]="fromPicker"
            appDateMask
            [formField]="committeeForm.from"
          />
          <mat-datepicker-toggle matIconSuffix [for]="fromPicker" />
          <mat-datepicker #fromPicker [touchUi]="isHandset()" />
          <mat-error>{{ fromError() }}</mat-error>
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
export class CommitteeDialog {
  protected readonly data = inject<CommitteeDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef =
    inject<MatDialogRef<CommitteeDialog, CommitteeAssignment>>(MatDialogRef);

  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<CommitteeModel>({ email: '', from: startOfToday() });

  protected readonly committeeForm = form(this.model, (path) => {
    required(path.email, { message: 'Introduce el email' });
    email(path.email, { message: 'Introduce un email válido' });
    required(path.from, { message: 'Introduce la fecha' });
  });

  protected readonly submitting = computed(() => this.committeeForm().submitting());
  protected readonly fromError = computed(() => {
    const error = this.committeeForm.from().errors()[0];
    if (!error) return '';
    return error.message ?? DATE_ERROR_MESSAGES[error.kind] ?? 'Fecha no válida';
  });

  private readonly submission: FormSubmitOptions<unknown, CommitteeModel> = {
    action: async () => {
      this.error.set(null);
      const { email, from } = this.model();
      try {
        const assignment = await firstValueFrom(
          this.data.save({
            email: email.trim(),
            sportId: this.data.sportId,
            from: toIsoDate(from!),
          }),
        );
        this.dialogRef.close(assignment);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
    onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.committeeForm, this.submission);
  }
}
