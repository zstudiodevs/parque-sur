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
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom, map, Observable } from 'rxjs';
import {
  AssignCoachRequest,
  COACH_ROLE_LABELS,
  CoachAssignment,
  CoachRole,
} from '../../../types/coach.type';
import { Category, CATEGORY_GENDER_OPTIONS } from '../../../types/sport.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { provideSpanishDates, startOfToday, toIsoDate } from '../../../utils/dates';
import { DateMask } from '../../../utils/date-mask';

export interface CoachDialogData {
  /** Categorías entre las que elegir (las activas del deporte). */
  categories: Category[];
  /** Categoría ya elegida (p. ej. desde el menú de una categoría). */
  categoryId?: string;
  save: (request: AssignCoachRequest) => Observable<CoachAssignment>;
}

interface CoachModel {
  email: string;
  categoryId: string;
  role: CoachRole;
  from: Date | null;
}

const DATE_ERROR_MESSAGES: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
};

/** Asigna un socio (por el email de su cuenta) como entrenador de una categoría. Se cierra con la asignación. */
@Component({
  selector: 'app-coach-dialog',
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
  template: `
    <h2 mat-dialog-title>Asignar entrenador</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">
          Tiene que ser socio activo del club. Escribe el email con el que se registró.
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
            [formField]="coachForm.email"
          />
          <mat-error>{{ coachForm.email().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Categoría</mat-label>
          <mat-select [formField]="coachForm.categoryId">
            @for (category of categories; track category.id) {
              <mat-option [value]="category.id">{{ category.label }}</mat-option>
            }
          </mat-select>
          <mat-error>{{ coachForm.categoryId().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <div class="row">
          <mat-form-field appearance="outline">
            <mat-label>Rol</mat-label>
            <mat-select [formField]="coachForm.role">
              @for (role of roles; track role[0]) {
                <mat-option [value]="role[0]">{{ role[1] }}</mat-option>
              }
            </mat-select>
          </mat-form-field>

          <mat-form-field appearance="outline">
            <mat-label>Desde</mat-label>
            <input
              matInput
              inputmode="numeric"
              placeholder="dd/mm/aaaa"
              appDateMask
              [matDatepicker]="fromPicker"
              [formField]="coachForm.from"
            />
            <mat-datepicker-toggle matIconSuffix [for]="fromPicker" />
            <mat-datepicker #fromPicker [touchUi]="isHandset()" />
            <mat-error>{{ fromError() }}</mat-error>
          </mat-form-field>
        </div>
      </mat-dialog-content>

      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">
          Cancelar
        </button>
        <button mat-flat-button type="submit" [disabled]="submitting()">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          Asignar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
})
export class CoachDialog {
  protected readonly data = inject<CoachDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CoachDialog, CoachAssignment>>(MatDialogRef);

  protected readonly roles = Object.entries(COACH_ROLE_LABELS) as [CoachRole, string][];
  /** "Sub 14 · Femenina": el nombre solo no distingue categorías de distinto género. */
  protected readonly categories = this.data.categories.map((category) => ({
    id: category.id,
    label: `${category.name} · ${CATEGORY_GENDER_OPTIONS.find((o) => o.value === category.gender)?.label ?? ''}`,
  }));
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<CoachModel>({
    email: '',
    categoryId: this.data.categoryId ?? '',
    role: 'HeadCoach',
    from: startOfToday(),
  });

  protected readonly coachForm = form(this.model, (path) => {
    required(path.email, { message: 'Introduce el email' });
    email(path.email, { message: 'Introduce un email válido' });
    required(path.categoryId, { message: 'Elige la categoría' });
    required(path.from, { message: 'Introduce la fecha' });
  });

  protected readonly submitting = computed(() => this.coachForm().submitting());
  protected readonly fromError = computed(() => {
    const error = this.coachForm.from().errors()[0];
    if (!error) return '';
    return error.message ?? DATE_ERROR_MESSAGES[error.kind] ?? 'Fecha no válida';
  });

  private readonly submission: FormSubmitOptions<unknown, CoachModel> = {
    action: async () => {
      this.error.set(null);
      const { email, categoryId, role, from } = this.model();
      try {
        const assignment = await firstValueFrom(
          this.data.save({ email: email.trim(), categoryId, role, from: toIsoDate(from!) }),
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
    void submit(this.coachForm, this.submission);
  }
}
