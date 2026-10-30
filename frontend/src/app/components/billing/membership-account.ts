import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, of, throwError } from 'rxjs';
import { ChargeDialog, ChargeDialogData } from '../../pages/admin/dialogs/charge-dialog';
import { PaymentDialog, PaymentDialogData } from '../../pages/admin/dialogs/payment-dialog';
import { RejectDialog, RejectDialogData } from '../../pages/admin/dialogs/reject-dialog';
import { BillingService } from '../../services/billing.service';
import { Account, Charge, Payment } from '../../types/billing.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { formatBillingMonth } from '../../utils/billing';
import { formatIsoDate } from '../../utils/dates';
import { formatMoney } from '../../utils/money';
import { BILLING_LIMITS } from '../../utils/validation';
import { AccountStatement } from './account-statement';

/** Sin estado de cuenta: el usuario no es el titular (403) o nunca tuvo afiliación (404). */
type NoAccount = 'notHolder' | 'none';

/**
 * Sección "Cuotas y pagos" de una afiliación. Sin `membershipId`, la del usuario (autogestión: solo la ve el
 * titular); con `membershipId`, la de esa afiliación para un Admin, que además registra pagos, genera cuotas a mano y
 * anula cuotas y pagos.
 */
@Component({
  selector: 'app-membership-account',
  imports: [AccountStatement, MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  template: `
    @if (noAccount() !== 'none') {
      <section class="section" aria-labelledby="account-title">
        <div class="section-header">
          <h2 id="account-title">Cuotas y pagos</h2>
          @if (isAdmin() && loaded(); as a) {
            <div class="section-actions">
              <button mat-stroked-button type="button" (click)="createCharge(a)">
                <mat-icon>post_add</mat-icon>
                Generar cuota
              </button>
              <button
                mat-flat-button
                type="button"
                [disabled]="a.balance === 0"
                (click)="registerPayment(a)"
              >
                <mat-icon>payments</mat-icon>
                Registrar pago
              </button>
            </div>
          }
        </div>

        @if (noAccount() === 'notHolder') {
          <p class="muted hint">Las cuotas las ve y las paga el titular de la afiliación.</p>
        } @else if (errorMessage(); as message) {
          <div class="alert" role="alert">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        } @else if (loaded(); as a) {
          <app-account-statement
            [account]="a"
            [mode]="isAdmin() ? 'admin' : 'member'"
            (voidCharge)="voidCharge($event)"
            (voidPayment)="voidPayment($event)"
          />
        } @else {
          <div class="state" aria-live="polite">
            <mat-progress-spinner mode="indeterminate" diameter="32" />
          </div>
        }
      </section>
    }
  `,
  styleUrls: ['../../pages/page.scss'],
  styles: `
    .section-actions {
      display: flex;
      flex-wrap: wrap;
      justify-content: flex-end;
      gap: var(--space-2);
    }

    .hint {
      margin: 0;
      font-size: 0.875rem;
    }
  `,
})
export class MembershipAccount {
  private readonly billingService = inject(BillingService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  /** La afiliación a mostrar (administración); sin él, la del usuario. */
  readonly membershipId = input<string | null>(null);

  protected readonly isAdmin = computed(() => this.membershipId() !== null);

  protected readonly account = rxResource<Account | NoAccount, string | null>({
    params: () => this.membershipId(),
    stream: ({ params }) =>
      params
        ? this.billingService.getAccount(params)
        : this.billingService.getMine().pipe(
            catchError((error: unknown) => {
              if (error instanceof HttpErrorResponse && error.status === HttpStatusCode.Forbidden)
                return of<NoAccount>('notHolder');
              if (error instanceof HttpErrorResponse && error.status === HttpStatusCode.NotFound)
                return of<NoAccount>('none');
              return throwError(() => error);
            }),
          ),
  });

  /** El estado de cuenta cargado (null mientras carga, si falló o si no hay). */
  protected readonly loaded = computed(() => {
    const value = this.account.hasValue() ? this.account.value() : null;
    return typeof value === 'object' ? value : null;
  });
  protected readonly noAccount = computed(() => {
    const value = this.account.hasValue() ? this.account.value() : null;
    return typeof value === 'string' ? value : null;
  });
  protected readonly errorMessage = computed(() => {
    const error = this.account.error();
    return error ? toApiErrorMessage(error) : null;
  });

  protected registerPayment(account: Account): void {
    this.dialog
      .open<PaymentDialog, PaymentDialogData, Account>(PaymentDialog, {
        data: {
          balance: account.balance,
          save: (request) => this.billingService.registerPayment(account.membershipId, request),
        },
      })
      .afterClosed()
      .subscribe((updated) => this.updated(updated, 'Pago registrado'));
  }

  protected createCharge(account: Account): void {
    this.dialog
      .open<ChargeDialog, ChargeDialogData, Account>(ChargeDialog, {
        data: {
          existingMonths: account.charges.filter((c) => c.status !== 'Voided').map((c) => c.month),
          save: (month) => this.billingService.createCharge(account.membershipId, month),
        },
      })
      .afterClosed()
      .subscribe((updated) => this.updated(updated, 'Cuota generada'));
  }

  protected voidCharge(charge: Charge): void {
    this.openVoid(
      `Anular la cuota de ${formatBillingMonth(charge.month)}`,
      'Deja de deberse. Queda en el historial con el motivo.',
      (reason) => this.billingService.voidCharge(charge.id, reason),
      'Cuota anulada',
    );
  }

  protected voidPayment(payment: Payment): void {
    this.openVoid(
      `Anular el pago de ${formatMoney(payment.amount)} del ${formatIsoDate(payment.paidOn)}`,
      'Los meses a los que se aplicó vuelven a deberse. Queda en el historial con el motivo.',
      (reason) => this.billingService.voidPayment(payment.id, reason),
      'Pago anulado',
    );
  }

  private openVoid(
    title: string,
    hint: string,
    save: RejectDialogData<Account>['save'],
    message: string,
  ): void {
    this.dialog
      .open<RejectDialog<Account>, RejectDialogData<Account>, Account>(RejectDialog, {
        data: { title, hint, save, action: 'Anular', maxLength: BILLING_LIMITS.voidReasonMax },
      })
      .afterClosed()
      .subscribe((updated) => this.updated(updated, message));
  }

  private updated(account: Account | undefined, message: string): void {
    if (!account) return;
    this.account.set(account);
    this.snackBar.open(message, undefined, { duration: 3000 });
  }
}
