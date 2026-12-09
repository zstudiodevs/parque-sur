import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  form,
  FormField,
  FormSubmitOptions,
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
import { firstValueFrom, map, Observable } from 'rxjs';
import { AddFeeRequest, Fee } from '../../../types/fee.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import {
  formatIsoDate,
  fromIsoDate,
  provideSpanishDates,
  startOfToday,
  toIsoDate,
} from '../../../utils/dates';
import { DateMask } from '../../../utils/date-mask';
import { parseAmount } from '../../../utils/money';
import { SPORT_LIMITS as L } from '../../../utils/validation';

export interface FeeDialogData {
  /** Título del diálogo ("Nuevo arancel", "Nueva cuota"). */
  title: string;
  /** Ayuda bajo el monto: a qué se aplica. */
  amountHint: string;
  /** Guarda el monto (el diálogo no conoce el recurso: deporte, plan…). */
  save: (request: AddFeeRequest) => Observable<Fee>;
  /** `validFrom` del último monto cargado (yyyy-MM-dd): el nuevo debe empezar después. */
  latestValidFrom?: string;
}

interface FeeModel {
  /** Texto del input; se interpreta con {@link parseAmount}. */
  amount: string;
  validFrom: Date | null;
}

const DATE_ERROR_MESSAGES: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
  matDatepickerMin: 'Debe ser posterior al último cargado',
};

/** Alta de un monto con vigencia (arancel de un deporte, cuota de un plan). Se cierra con el monto creado. */
@Component({
  selector: 'app-fee-dialog',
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
  ],
  // Proveedores de fechas a nivel de componente: en la raíz arrastrarían el datepicker al bundle inicial.
  providers: [provideSpanishDates()],
  templateUrl: './fee-dialog.html',
  styleUrl: '../../../components/dialog-form.scss',
})
export class FeeDialog {
  protected readonly data = inject<FeeDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<FeeDialog, Fee>>(MatDialogRef);

  /** Primer día permitido: el siguiente al último monto (o sin límite si no hay ninguno). */
  protected readonly minDate = this.data.latestValidFrom
    ? nextDay(fromIsoDate(this.data.latestValidFrom))
    : null;
  protected readonly latestLabel = this.data.latestValidFrom
    ? formatIsoDate(this.data.latestValidFrom)
    : null;
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<FeeModel>({
    amount: '',
    validFrom: laterOf(firstOfNextMonth(), this.minDate),
  });

  protected readonly feeForm = form(this.model, (path) => {
    required(path.amount, { message: 'Introduce el monto' });
    validate(path.amount, ({ value }) => {
      const amount = parseAmount(value());
      if (amount === null) return undefined;
      if (Number.isNaN(amount)) return { kind: 'amount', message: 'Introduce un monto válido' };
      if (Math.round(amount * 100) / 100 !== amount) {
        return { kind: 'amountDecimals', message: `Máximo ${L.feeDecimals} decimales` };
      }
      return undefined;
    });

    required(path.validFrom, { message: 'Introduce la fecha' });
    validate(path.validFrom, ({ value }) => {
      const date = value();
      return date && this.minDate && date < this.minDate
        ? { kind: 'validFromMin', message: 'Debe ser posterior al último cargado' }
        : undefined;
    });
  });

  protected readonly submitting = computed(() => this.feeForm().submitting());
  protected readonly validFromError = computed(() => {
    const error = this.feeForm.validFrom().errors()[0];
    if (!error) return '';
    return error.message ?? DATE_ERROR_MESSAGES[error.kind] ?? 'Fecha no válida';
  });
  protected readonly startsToday = computed(() => {
    const date = this.model().validFrom;
    return !!date && date <= startOfToday();
  });

  private readonly submission: FormSubmitOptions<unknown, FeeModel> = {
    action: async () => {
      this.error.set(null);
      const { amount, validFrom } = this.model();
      try {
        const fee = await firstValueFrom(
          this.data.save({
            amount: parseAmount(amount)!,
            validFrom: toIsoDate(validFrom!),
          }),
        );
        this.dialogRef.close(fee);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.feeForm, this.submission);
  }
}

function nextDay(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + 1);
}

/** Los montos suelen empezar a principio de mes. */
function firstOfNextMonth(): Date {
  const today = startOfToday();
  return new Date(today.getFullYear(), today.getMonth() + 1, 1);
}

function laterOf(date: Date, other: Date | null): Date {
  return other && other > date ? other : date;
}
