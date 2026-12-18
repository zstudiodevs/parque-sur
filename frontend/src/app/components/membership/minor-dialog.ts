import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  form,
  FormField,
  FormSubmitOptions,
  maxDate,
  maxLength,
  minLength,
  required,
  submit,
  validate,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom, map, Observable } from 'rxjs';
import { AddMinorRequest, Membership } from '../../types/membership.type';
import { Gender, GENDER_OPTIONS } from '../../types/user.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { provideSpanishDates, startOfToday, toIsoDate } from '../../utils/dates';
import { DateMask } from '../../utils/date-mask';
import { ageFrom } from '../../utils/membership';
import { personNameRule } from '../../utils/safe-text';
import { MEMBERSHIP_LIMITS, USER_LIMITS as L } from '../../utils/validation';

export interface MinorDialogData {
  save: (request: AddMinorRequest) => Observable<Membership>;
}

interface MinorModel {
  firstName: string;
  lastName: string;
  birthDate: Date | null;
  gender: Gender | '';
}

const DATE_ERROR_MESSAGES: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
  matDatepickerMax: 'La fecha no puede ser futura',
};

/** Suma al grupo familiar a un menor de 15 sin cuenta. Se cierra con la afiliación actualizada. */
@Component({
  selector: 'app-minor-dialog',
  imports: [
    FormField,
    MatButtonModule,
    DateMask,
    MatDatepickerModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  // Proveedores de fechas a nivel de componente: en la raíz arrastrarían el datepicker al bundle inicial.
  providers: [provideSpanishDates()],
  templateUrl: './minor-dialog.html',
  styleUrl: '../dialog-form.scss',
})
export class MinorDialog {
  private readonly data = inject<MinorDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<MinorDialog, Membership>>(MatDialogRef);

  protected readonly genderOptions = GENDER_OPTIONS;
  protected readonly dependentMaxAge = MEMBERSHIP_LIMITS.dependentMaxAge;
  protected readonly today = startOfToday();
  protected readonly birthDateStartAt = new Date(this.today.getFullYear() - 8, 0, 1);
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<MinorModel>({
    firstName: '',
    lastName: '',
    birthDate: null,
    gender: '',
  });

  protected readonly minorForm = form(this.model, (path) => {
    for (const key of ['firstName', 'lastName'] as const) {
      required(path[key], {
        message: key === 'firstName' ? 'Introduce el nombre' : 'Introduce los apellidos',
      });
      minLength(path[key], L[key].min, { message: `Mínimo ${L[key].min} caracteres` });
      maxLength(path[key], L[key].max, { message: `Máximo ${L[key].max} caracteres` });
      personNameRule(path[key]);
    }

    required(path.birthDate, { message: 'Introduce la fecha de nacimiento' });
    maxDate(path.birthDate, this.today, { message: 'La fecha no puede ser futura' });
    validate(path.birthDate, ({ value }) => {
      const date = value();
      return date && ageFrom(toIsoDate(date)) >= MEMBERSHIP_LIMITS.dependentMaxAge
        ? {
            kind: 'dependentMaxAge',
            message: `Debe ser menor de ${MEMBERSHIP_LIMITS.dependentMaxAge}`,
          }
        : undefined;
    });

    required(path.gender, { message: 'Elige una opción' });
  });

  protected readonly submitting = computed(() => this.minorForm().submitting());
  protected readonly birthDateError = computed(() => {
    const error = this.minorForm.birthDate().errors()[0];
    if (!error) return '';
    return error.message ?? DATE_ERROR_MESSAGES[error.kind] ?? 'Fecha no válida';
  });

  private readonly submission: FormSubmitOptions<unknown, MinorModel> = {
    action: async () => {
      this.error.set(null);
      const { firstName, lastName, birthDate, gender } = this.model();
      try {
        const membership = await firstValueFrom(
          this.data.save({
            firstName: firstName.trim(),
            lastName: lastName.trim(),
            birthDate: toIsoDate(birthDate!),
            gender: gender as Gender,
          }),
        );
        this.dialogRef.close(membership);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.minorForm, this.submission);
  }
}
