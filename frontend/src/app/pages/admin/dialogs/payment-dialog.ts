import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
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
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom, map, Observable } from 'rxjs';
import { Account, PaymentMethod, RegisterPaymentRequest } from '../../../types/billing.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { PAYMENT_METHODS } from '../../../utils/billing';
import { provideSpanishDates, startOfToday, toIsoDate } from '../../../utils/dates';
import { DateMask } from '../../../utils/date-mask';
import { formatMoney, parseAmount } from '../../../utils/money';
import { freeTextRule } from '../../../utils/safe-text';
import { BILLING_LIMITS as L } from '../../../utils/validation';

export interface PaymentDialogData {
  /** Lo que se debe hoy (incluida la cuota que todavía no venció): el pago no puede superarlo. */
  balance: number;
  /** Registra el pago (el diálogo no conoce la afiliación). */
  save: (request: RegisterPaymentRequest) => Observable<Account>;
}

interface PaymentModel {
  /** Texto del input; se interpreta con {@link parseAmount}. */
  amount: string;
  method: PaymentMethod;
  paidOn: Date | null;
  note: string;
}

const DATE_ERROR_MESSAGES: Record<string, string> = {
  matDatepickerParse: 'Fecha no válida. Usa el formato dd/mm/aaaa',
  matDatepickerMax: 'No puede ser una fecha futura',
};

/** Registrar un pago de una afiliación (se aplica a las cuotas más viejas primero). Se cierra con el estado de cuenta. */
@Component({
  selector: 'app-payment-dialog',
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
    <h2 mat-dialog-title>Registrar pago</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }

        <mat-form-field appearance="outline">
          <mat-label>Monto</mat-label>
          <span matTextPrefix>$&nbsp;</span>
          <input matInput inputmode="decimal" autocomplete="off" [formField]="paymentForm.amount" />
          <mat-hint
            >Debe {{ formatMoney(data.balance) }}; se aplica a lo más viejo primero</mat-hint
          >
          <mat-error>{{ paymentForm.amount().errors()[0]?.message }}</mat-error>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Medio de pago</mat-label>
          <mat-select [formField]="paymentForm.method">
            @for (method of methods; track method.value) {
              <mat-option [value]="method.value">{{ method.label }}</mat-option>
            }
          </mat-select>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Fecha del pago</mat-label>
          <input
            matInput
            inputmode="numeric"
            placeholder="dd/mm/aaaa"
            appDateMask
            [matDatepicker]="paidOnPicker"
            [max]="today"
            [formField]="paymentForm.paidOn"
          />
          <mat-datepicker-toggle matIconSuffix [for]="paidOnPicker" />
          <mat-datepicker #paidOnPicker [touchUi]="isHandset()" />
          <mat-error>{{ paidOnError() }}</mat-error>
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>Nota (opcional)</mat-label>
          <input matInput autocomplete="off" [formField]="paymentForm.note" />
          <mat-hint>N.º de comprobante, quién pagó…</mat-hint>
          <mat-error>{{ paymentForm.note().errors()[0]?.message }}</mat-error>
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
          Registrar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
})
export class PaymentDialog {
  protected readonly data = inject<PaymentDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<PaymentDialog, Account>>(MatDialogRef);

  protected readonly formatMoney = formatMoney;
  protected readonly today = startOfToday();
  protected readonly methods = (Object.keys(PAYMENT_METHODS) as PaymentMethod[]).map((value) => ({
    value,
    label: PAYMENT_METHODS[value],
  }));
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<PaymentModel>({
    // Lo habitual es pagar todo lo que se debe
    amount: this.data.balance > 0 ? String(this.data.balance).replace('.', ',') : '',
    method: 'Cash',
    paidOn: startOfToday(),
    note: '',
  });

  protected readonly paymentForm = form(this.model, (path) => {
    required(path.amount, { message: 'Introduce el monto' });
    validate(path.amount, ({ value }) => {
      const amount = parseAmount(value());
      if (amount === null) return undefined;
      if (Number.isNaN(amount) || amount <= 0) {
        return { kind: 'amount', message: 'Introduce un monto mayor que cero' };
      }
      if (Math.round(amount * 100) / 100 !== amount) {
        return { kind: 'amountDecimals', message: `Máximo ${L.amountDecimals} decimales` };
      }
      if (amount > this.data.balance) {
        return {
          kind: 'amountMax',
          message: `No puede superar lo que debe (${formatMoney(this.data.balance)})`,
        };
      }
      return undefined;
    });
    required(path.paidOn, { message: 'Introduce la fecha' });
    validate(path.paidOn, ({ value }) => {
      const date = value();
      return date && date > this.today
        ? { kind: 'paidOnMax', message: 'No puede ser una fecha futura' }
        : undefined;
    });
    maxLength(path.note, L.noteMax, { message: `Máximo ${L.noteMax} caracteres` });
    freeTextRule(path.note);
  });

  protected readonly submitting = computed(() => this.paymentForm().submitting());
  protected readonly paidOnError = computed(() => {
    const error = this.paymentForm.paidOn().errors()[0];
    if (!error) return '';
    return error.message ?? DATE_ERROR_MESSAGES[error.kind] ?? 'Fecha no válida';
  });

  private readonly submission: FormSubmitOptions<unknown, PaymentModel> = {
    action: async () => {
      this.error.set(null);
      const { amount, method, paidOn, note } = this.model();
      try {
        const account = await firstValueFrom(
          this.data.save({
            amount: parseAmount(amount)!,
            method,
            paidOn: toIsoDate(paidOn!),
            note: note.trim() || null,
          }),
        );
        this.dialogRef.close(account);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.paymentForm, this.submission);
  }
}
