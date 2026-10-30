import { Component, computed, inject, signal } from '@angular/core';
import { form, FormField, FormSubmitOptions, required, submit } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatFormFieldModule } from '@angular/material/form-field';
import { firstValueFrom, Observable } from 'rxjs';
import { Account } from '../../../types/billing.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatBillingMonth, toBillingMonth } from '../../../utils/billing';
import { startOfToday } from '../../../utils/dates';

export interface ChargeDialogData {
  /** Meses que la afiliación ya tiene (sin anular), `yyyy-MM`: no se ofrecen. */
  existingMonths: string[];
  /** Genera la cuota de ese mes (el diálogo no conoce la afiliación). */
  save: (month: string) => Observable<Account>;
}

/** Cuántos meses hacia atrás se ofrecen. */
const MONTHS_BACK = 12;

/**
 * Generar a mano la cuota de un mes con las cuotas vigentes hoy (p. ej. una afiliación aprobada a mitad de mes, que
 * el proceso mensual no incluyó). Se cierra con el estado de cuenta.
 */
@Component({
  selector: 'app-charge-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  template: `
    <h2 mat-dialog-title>Generar cuota</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        @if (months.length === 0) {
          <p class="group-label">Ya tiene la cuota de todos los meses recientes.</p>
        } @else {
          <mat-form-field appearance="outline">
            <mat-label>Mes</mat-label>
            <mat-select [formField]="chargeForm.month">
              @for (month of months; track month) {
                <mat-option [value]="month">{{ formatBillingMonth(month) }}</mat-option>
              }
            </mat-select>
            <mat-hint>Con la cuota del plan y los aranceles vigentes hoy</mat-hint>
            <mat-error>{{ chargeForm.month().errors()[0]?.message }}</mat-error>
          </mat-form-field>
        }
      </mat-dialog-content>

      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">
          Cancelar
        </button>
        <button mat-flat-button type="submit" [disabled]="submitting() || months.length === 0">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          Generar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
})
export class ChargeDialog {
  protected readonly data = inject<ChargeDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ChargeDialog, Account>>(MatDialogRef);

  protected readonly formatBillingMonth = formatBillingMonth;
  /** El mes en curso y los anteriores que todavía no tienen cuota. */
  protected readonly months = recentMonths().filter((m) => !this.data.existingMonths.includes(m));

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal({ month: this.months[0] ?? '' });
  protected readonly chargeForm = form(this.model, (path) => {
    required(path.month, { message: 'Elige el mes' });
  });
  protected readonly submitting = computed(() => this.chargeForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, { month: string }> = {
    action: async () => {
      this.error.set(null);
      try {
        this.dialogRef.close(await firstValueFrom(this.data.save(this.model().month)));
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.chargeForm, this.submission);
  }
}

/** `yyyy-MM` del mes en curso hacia atrás. */
function recentMonths(): string[] {
  const today = startOfToday();
  return Array.from({ length: MONTHS_BACK }, (_, i) =>
    toBillingMonth(new Date(today.getFullYear(), today.getMonth() - i, 1)),
  );
}
